// Mirrors ReferenceSeed and PlatformCatalog on the API (countries, currencies, industries, modules, permissions).

export const COUNTRIES: readonly { code: string; en: string; ar: string; currency: string }[] = [
  { code: 'SA', en: 'Saudi Arabia', ar: 'المملكة العربية السعودية', currency: 'SAR' },
  { code: 'AE', en: 'United Arab Emirates', ar: 'الإمارات العربية المتحدة', currency: 'AED' },
  { code: 'KW', en: 'Kuwait', ar: 'الكويت', currency: 'KWD' },
  { code: 'BH', en: 'Bahrain', ar: 'البحرين', currency: 'BHD' },
  { code: 'QA', en: 'Qatar', ar: 'قطر', currency: 'QAR' },
  { code: 'OM', en: 'Oman', ar: 'عُمان', currency: 'OMR' },
  { code: 'EG', en: 'Egypt', ar: 'مصر', currency: 'EGP' },
  { code: 'JO', en: 'Jordan', ar: 'الأردن', currency: 'JOD' },
  { code: 'US', en: 'United States', ar: 'الولايات المتحدة', currency: 'USD' },
  { code: 'GB', en: 'United Kingdom', ar: 'المملكة المتحدة', currency: 'GBP' },
  { code: 'DE', en: 'Germany', ar: 'ألمانيا', currency: 'EUR' },
  { code: 'FR', en: 'France', ar: 'فرنسا', currency: 'EUR' },
  { code: 'CN', en: 'China', ar: 'الصين', currency: 'CNY' },
  { code: 'IN', en: 'India', ar: 'الهند', currency: 'INR' },
  { code: 'PK', en: 'Pakistan', ar: 'باكستان', currency: 'PKR' },
  { code: 'TR', en: 'Türkiye', ar: 'تركيا', currency: 'TRY' },
];

export const CURRENCIES: readonly string[] = [
  'SAR', 'AED', 'KWD', 'BHD', 'QAR', 'OMR', 'EGP', 'JOD', 'USD', 'EUR', 'GBP', 'CNY', 'INR', 'PKR', 'TRY', 'JPY', 'CHF',
];

export const INDUSTRIES: readonly string[] = ['Restaurant', 'Retail', 'Construction', 'Healthcare', 'Hospitality', 'General'];

export const TIME_ZONES: readonly string[] = [
  'Asia/Riyadh', 'Asia/Dubai', 'Asia/Kuwait', 'Asia/Bahrain', 'Asia/Qatar', 'Asia/Muscat', 'Africa/Cairo', 'Asia/Amman',
  'Europe/London', 'Europe/Berlin', 'Europe/Paris', 'Europe/Istanbul', 'Asia/Karachi', 'Asia/Kolkata', 'Asia/Shanghai',
  'America/New_York', 'America/Chicago', 'America/Los_Angeles', 'UTC',
];

export const Permissions = {
  settingsManage: 'Organization.Settings.Manage',
  branchView: 'Organization.Branch.View',
  userView: 'Organization.User.View',
  userManage: 'Organization.User.Manage',
  roleManage: 'Organization.Role.Manage',
  productView: 'Catalog.Product.View',
  supplierView: 'Suppliers.Supplier.View',
  requestView: 'Procurement.Request.View',
  purchaseOrderView: 'Procurement.PurchaseOrder.View',
  stockView: 'Inventory.Stock.View',
  reportView: 'Reporting.Report.View',
} as const;
