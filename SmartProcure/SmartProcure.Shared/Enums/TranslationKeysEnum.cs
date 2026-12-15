namespace SmartProcure.Shared.Enums
{
    public static class TranslationKeysEnum
    {
        #region General Response Messages
        public const string AddedSuccessfully = "AddedSuccessfully";
        public const string UpdatedSuccessfully = "UpdatedSuccessfully";
        public const string DeletedSuccessfully = "DeletedSuccessfully";
        public const string RetrievedSuccessfully = "RetrievedSuccessfully";
        public const string InputError = "InputError";
        public const string Forbidden = "Forbidden";
        public const string UnauthorizedAccess = "UnauthorizedAccess";
        public const string SuccessLogin = "SuccessLogin";
        public const string UserNotFound = "UserNotFound";
        public const string InvalidUsernameOrPassword = "InvalidUsernameOrPassword";
        public const string IncorrectOldPassword = "IncorrectOldPassword";
        public const string RequiredFields = "RequiredFields";
        public const string NotFound = "NotFound";
        public const string FaildDatabaseConnection = "FaildDatabaseConnection";
        public const string FailedUploadAttachment = "FailedUploadAttachment";
        public const string ErrorOccurred = "ErrorOccurred";
        public const string UnknownIpAddress = "UnknownIpAddress";
        #endregion

        #region Accounts & Organization
        public const string RegisteredSuccessfully = "RegisteredSuccessfully";
        public const string EmailAlreadyExists = "EmailAlreadyExists";
        public const string SlugAlreadyExists = "SlugAlreadyExists";
        public const string WeakPassword = "WeakPassword";
        public const string PasswordChanged = "PasswordChanged";
        public const string AccountInactive = "AccountInactive";
        public const string OrganizationSuspended = "OrganizationSuspended";
        public const string PlanLimitReached = "PlanLimitReached";
        public const string CannotChangeOwner = "CannotChangeOwner";
        public const string MfaRequired = "MfaRequired";
        public const string MfaSetupRequired = "MfaSetupRequired";
        public const string MfaCodeInvalid = "MfaCodeInvalid";
        public const string MfaEnabled = "MfaEnabled";
        #endregion

        #region Procurement & Stock
        public const string CodeAlreadyExists = "CodeAlreadyExists";
        public const string InvalidStatusTransition = "InvalidStatusTransition";
        public const string NoLines = "NoLines";
        public const string InvalidQuantity = "InvalidQuantity";
        public const string ReceiveExceedsOrdered = "ReceiveExceedsOrdered";
        public const string InsufficientStock = "InsufficientStock";
        public const string OnlyDraftCanBeEdited = "OnlyDraftCanBeEdited";
        public const string ReasonRequired = "ReasonRequired";
        #endregion
    }
}
