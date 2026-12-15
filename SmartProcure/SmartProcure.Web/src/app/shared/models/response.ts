export interface ApiResponse<T> {
  success: boolean;
  message?: string;
  errorList?: string[];
  result: T;
}
