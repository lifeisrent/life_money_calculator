using System;
using System.Collections.Generic;

namespace Calculator
{
    public enum TxnType
    {
        Income,
        Withdrawal,
        RevolvingUsage
    }

    public enum WithdrawalCategory
    {
        Uncategorized,
        Food,
        Housing,
        Transportation,
        Leisure,
        Maintenance
    }

    public class CashTxn
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public DateTime Date { get; set; } = DateTime.Today;
        public string Name { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public TxnType Type { get; set; }
        public WithdrawalCategory Category { get; set; } = WithdrawalCategory.Uncategorized;
    }

    public enum FeeRoundingRule
    {
        Round,
        Floor,
        Ceiling
    }

    public enum PaymentMode
    {
        Fixed,
        PercentOfOriginal,
        CashflowBased
    }

    // Sub-option for CashflowBased
    public enum CashflowStrategy
    {
        AllAvailable,
        CapByTarget
    }

    public class RevolvingConfig
    {
        // Inputs
        public decimal InitialBalance { get; set; }
        public decimal APR { get; set; } = 15.8m;
        public FeeRoundingRule RoundingRule { get; set; } = FeeRoundingRule.Round;
        
        public PaymentMode Mode { get; set; } = PaymentMode.Fixed;

        // Mode 1: Fixed
        public decimal FixedPayment { get; set; }

        // Mode 2: % of Original
        public int PercentOfOriginal { get; set; } = 10; // 10 to 100

        // Mode 3: Cashflow params
        public CashflowStrategy CFStrategy { get; set; } = CashflowStrategy.AllAvailable;
        public decimal Buffer { get; set; } = 0m;
        
        // Target payment cap for Mode 3B
        public decimal TargetPaymentCap { get; set; } // If using CapByTarget
    }

    public class PayoffRow
    {
        public string Month { get; set; } // YYYY-MM
        public decimal StartBalance { get; set; }
        public decimal NewUsage { get; set; }
        public decimal Fee { get; set; }
        public decimal AvailableCash { get; set; } // Extra for visibility
        public decimal PlannedPayment { get; set; }
        public decimal ActualPayment { get; set; }
        public decimal EndBalance { get; set; }
        public bool IsPaidOff => EndBalance <= 0;
    }

    public class AppData
    {
        public List<CashTxn> Transactions { get; set; } = new List<CashTxn>();
        public RevolvingConfig Revolving { get; set; } = new RevolvingConfig();
        // Persist last selected month if desired, or just handle in UI defaults
        public DateTime LastSelectedMonth { get; set; } = DateTime.Today;
    }
}
