namespace SmartProcure.Application.Shared
{
    /// <summary>Document numbers per organization: PR-000001, PO-000001, GRN-000001, ADJ-000001.</summary>
    public static class DocumentNumber
    {
        public const string PurchaseRequest = "PR";
        public const string PurchaseOrder = "PO";
        public const string GoodsReceipt = "GRN";
        public const string StockAdjustment = "ADJ";

        public static string Next(string prefix, string? lastNumber)
        {
            var last = 0;
            if (!string.IsNullOrEmpty(lastNumber))
            {
                var dash = lastNumber.LastIndexOf('-');
                int.TryParse(dash >= 0 ? lastNumber[(dash + 1)..] : lastNumber, out last);
            }
            return $"{prefix}-{last + 1:D6}";
        }
    }
}
