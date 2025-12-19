using System;
using System.Collections.Generic;
using System.Linq;

namespace Calculator
{
    public class PayoffResult
    {
        public List<PayoffRow> Schedule { get; set; } = new List<PayoffRow>();
        public int MonthsToPayoff { get; set; }
        public decimal TotalFees { get; set; }
        public decimal TotalPaid { get; set; }
        public bool IsPaidOff { get; set; }
        public string WarningMessage { get; set; }
    }

    public static class RevolvingEngine
    {
        public static PayoffResult Calculate(RevolvingConfig config, List<CashTxn> transactions, DateTime startMonth)
        {
            var result = new PayoffResult();
            
            decimal balance = config.InitialBalance;
            decimal apr = config.APR;
            decimal monthlyRate = (apr / 100m) / 12m;
            
            DateTime currentMonth = new DateTime(startMonth.Year, startMonth.Month, 1);
            
            int monthCount = 0;
            const int MAX_MONTHS = 600;
            int lowPaymentCount = 0; // count months where payment <= fee

            while (balance > 0 && monthCount < MAX_MONTHS)
            {
                monthCount++;

                decimal startBalanceForRow = balance;
                
                // 1. Add New Usage
                decimal newUsage = CashflowService.GetMonthlyUsage(currentMonth, transactions);
                balance += newUsage;

                // 2. Calculate Fee
                decimal rawFee = balance * monthlyRate;
                decimal fee = ApplyRounding(rawFee, config.RoundingRule);

                // 3. Balance before payment
                decimal balanceBefore = balance + fee;

                // 4. Determine Planned Payment
                decimal planned = 0;

                if (config.Mode == PaymentMode.Fixed)
                {
                    planned = config.FixedPayment;
                }
                else if (config.Mode == PaymentMode.PercentOfOriginal)
                {
                    planned = config.InitialBalance * (config.PercentOfOriginal / 100m);
                }
                else // CashflowBased
                {
                    // Get available for THIS specific month
                    decimal available = CashflowService.GetAvailableForDebt(currentMonth, transactions, config.Buffer);
                    
                    if (config.CFStrategy == CashflowStrategy.AllAvailable)
                    {
                        planned = available;
                    }
                    else // CapByTarget
                    {
                        // Target could be implemented variously, assuming config has a generic "TargetPaymentCap" 
                        // or we interpret "TargetPayment" as Fixed/Percent config. 
                        // The prompt says "Target can be Fixed or %-based". 
                        // I will use TargetPaymentCap from config for simplicity, 
                        // but if the user switches modes, UI should populate it.
                        // Let's assume TargetPaymentCap is what we use here.
                        planned = Math.Min(available, config.TargetPaymentCap);
                    }
                }

                // 5. Apply Payment
                decimal actual = Math.Min(planned, balanceBefore);
                
                // Track low payments (if we are barely covering fee+usage or just fee?)
                // Warning logic: if ActualPayment <= Fee. (Usage isn't fee, but it prevents principal drop).
                // Principal reduction = ActualPayment - Fee. 
                // If Principal Reduction < NewUsage, Debt grows.
                // The prompt asked for specific warning "ActualPayment <= Fee". I'll stick to that.
                if (actual <= fee && balanceBefore > 0)
                {
                    lowPaymentCount++;
                }

                decimal endBalance = balanceBefore - actual;

                // Add Row
                var row = new PayoffRow
                {
                    Month = currentMonth.ToString("yyyy-MM"),
                    StartBalance = startBalanceForRow,
                    NewUsage = newUsage,
                    Fee = fee,
                    PlannedPayment = planned,
                    ActualPayment = actual,
                    EndBalance = endBalance,
                    // Store available just for reference if needed? Logic doesn't demand it in row but suggested in prompt.
                    // Recalculating here isn't expensive but we already got it for mode 3.
                    // For other modes, let's just calc it for display.
                    AvailableCash = CashflowService.GetAvailableForDebt(currentMonth, transactions, config.Buffer) 
                };
                result.Schedule.Add(row);

                // Update totals
                result.TotalFees += fee;
                result.TotalPaid += actual;

                // Prepare next loop
                balance = endBalance;
                
                // If balance is 0 or less (should be 0 due to min logic), we are done with this month logic.
                // Loop condition handles exit.

                currentMonth = currentMonth.AddMonths(1);
            }

            result.IsPaidOff = balance <= 0;
            result.MonthsToPayoff = result.IsPaidOff ? monthCount : MAX_MONTHS;
            
            if (!result.IsPaidOff)
            {
                result.WarningMessage = "Cannot pay off within 600 months.";
            }
            else if (lowPaymentCount > 5) // Arbitrary threshold for warning
            {
                result.WarningMessage = "Warning: Multiple payments were less than fees.";
            }

            return result;
        }

        private static decimal ApplyRounding(decimal value, FeeRoundingRule rule)
        {
            switch (rule)
            {
                case FeeRoundingRule.Ceiling: return Math.Ceiling(value);
                case FeeRoundingRule.Floor: return Math.Floor(value);
                case FeeRoundingRule.Round: default: return Math.Round(value, 0, MidpointRounding.AwayFromZero);
            }
        }
    }
}
