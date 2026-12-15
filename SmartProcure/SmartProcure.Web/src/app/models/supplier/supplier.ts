export interface SupplierDTO {
  id: number;
  code: string;
  name: string;
  nameAr?: string | null;
  contactPerson?: string | null;
  email?: string | null;
  phone?: string | null;
  taxNumber?: string | null;
  address?: string | null;
  countryId?: number | null;
  countryName?: string;
  paymentTermId?: number | null;
  paymentTermName?: string;
  statusId: number | null;
  statusName?: string;
  notes?: string | null;
  createdAt?: string;
}
