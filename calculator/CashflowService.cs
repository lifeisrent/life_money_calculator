using System;
using System.Collections.Generic;
using System.Linq;

namespace Calculator
{
    public class MonthlyResult
    {
        public decimal Income { get; set; }
        public decimal Withdrawal { get; set; }
        public decimal Net => Income - Withdrawal;
    }

    public static class CashflowService
    {
        public static MonthlyResult CalculateMonth(DateTime month, IEnumerable<CashTxn> transactions)
        {
            var txsInMonth = transactions.Where(t => t.Date.Year == month.Year && t.Date.Month == month.Month);
            
            decimal income = 0;
            decimal withdrawal = 0;

            foreach (var t in txsInMonth)
            {
                if (t.Type == TxnType.Income)
                    income += t.Amount;
                else if (t.Type == TxnType.Withdrawal)
                    withdrawal += t.Amount;
            }

            return new MonthlyResult
            {
                Income = income,
                Withdrawal = withdrawal
            };
        }

        public static decimal GetAvailableForDebt(DateTime month, IEnumerable<CashTxn> transactions, decimal buffer)
        {
            var res = CalculateMonth(month, transactions);
            // Available(M) = max(0, Net(M) - Buffer)
            decimal val = res.Net - buffer;
            return val > 0 ? val : 0;
        }

        public static decimal GetMonthlyUsage(DateTime month, IEnumerable<CashTxn> transactions)
        {
             return transactions
                .Where(t => t.Date.Year == month.Year && t.Date.Month == month.Month && t.Type == TxnType.RevolvingUsage)
                .Sum(t => t.Amount);
        }
    }
}
