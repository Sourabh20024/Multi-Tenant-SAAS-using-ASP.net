export type ComplaintPriority = 'Low' | 'Medium' | 'High' | 'Critical';

export type ComplaintStatus =
    | 'New'
    | 'Assigned'
    | 'InProgress'
    | 'WaitingForResident'
    | 'WaitingForVendor'
    | 'Resolved'
    | 'Closed'
    | 'Escalated';
