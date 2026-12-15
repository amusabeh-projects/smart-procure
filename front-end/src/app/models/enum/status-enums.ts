export enum RequestStatus {
    Draft = 1,
    Submitted = 2,
    Approved = 3,
    Rejected = 4,
    Cancelled = 5,
    Ordered = 6
}

export enum PurchaseOrderStatus {
    Draft = 1,
    Issued = 2,
    PartiallyReceived = 3,
    Received = 4,
    Cancelled = 5
}

export enum SupplierStatus {
    Active = 1,
    Blocked = 2
}
