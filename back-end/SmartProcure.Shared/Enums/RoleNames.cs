namespace SmartProcure.Shared.Enums
{
    /// <summary>Role names as they appear in the JWT role claim, for [Authorize(Roles = ...)].</summary>
    public static class RoleNames
    {
        public const string Owner = "Owner";
        public const string Admin = "Admin";
        public const string Purchaser = "Purchaser";
        public const string Approver = "Approver";
        public const string Storekeeper = "Storekeeper";
        public const string Requester = "Requester";

        public const string OwnerAdmin = "Owner,Admin";
        public const string OwnerAdminPurchaser = "Owner,Admin,Purchaser";
        public const string OwnerAdminApprover = "Owner,Admin,Approver";
        public const string OwnerAdminStorekeeper = "Owner,Admin,Storekeeper";
        public const string OwnerAdminPurchaserStorekeeper = "Owner,Admin,Purchaser,Storekeeper";
    }
}
