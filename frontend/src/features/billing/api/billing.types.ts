export type InvoiceStatus = 'Draft' | 'Approved' | 'Issued' | 'PartiallyPaid' | 'Paid' | 'Overdue' | 'Cancelled';

export type InvoiceItemType = 'Rent' | 'SecurityDeposit' | 'Utility' | 'LateFee' | 'Discount' | 'Adjustment';

export type PaymentStatus = 'Initiated' | 'PendingVerification' | 'Successful' | 'Failed' | 'Refunded';

export type PaymentMethod = 'Cash' | 'Card' | 'UPI' | 'BankTransfer' | 'NetBanking';
