using SmartProcure.Application.Interfaces.Common;
using SmartProcure.Application.Interfaces.Dashboard;
using SmartProcure.Application.Shared;
using SmartProcure.Domain.DTOs.DashboardDTOs;
using SmartProcure.Domain.Enums.Lookups;
using SmartProcure.Infrastructure.Interfaces.Common;
using SmartProcure.Infrastructure.Interfaces.Security;
using SmartProcure.Shared.Enums;
using Microsoft.EntityFrameworkCore;

namespace SmartProcure.Application.Services.Dashboard
{
    public class DashboardService : IDashboardService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILocalizationService _localizationService;
        private readonly ICurrentUserService _currentUserService;

        public DashboardService(
            IUnitOfWork unitOfWork,
            ILocalizationService localizationService,
            ICurrentUserService currentUserService
            )
        {
            _unitOfWork = unitOfWork;
            _localizationService = localizationService;
            _currentUserService = currentUserService;
        }

        public async Task<Response<DashboardSummaryDTO>> GetSummary()
        {
            var userId = _currentUserService.UserId;
            var openOrderStatuses = new[] { (int)PurchaseOrderStatusEnum.Draft, (int)PurchaseOrderStatusEnum.Issued, (int)PurchaseOrderStatusEnum.PartiallyReceived };
            var tenant = await _unitOfWork.TenantRepository.GetByIdAsync(_currentUserService.TenantId, x => x.Include(x => x.Currency));

            var summary = new DashboardSummaryDTO
            {
                MyOpenRequests = await _unitOfWork.PurchaseRequestRepository.GetCountAsync(x => x.RequesterId == userId
                    && (x.StatusId == (int)RequestStatusEnum.Draft || x.StatusId == (int)RequestStatusEnum.Submitted)),
                RequestsAwaitingApproval = await _unitOfWork.PurchaseRequestRepository.GetCountAsync(x => x.StatusId == (int)RequestStatusEnum.Submitted),
                ApprovedRequestsToOrder = await _unitOfWork.PurchaseRequestRepository.GetCountAsync(x => x.StatusId == (int)RequestStatusEnum.Approved),
                OpenPurchaseOrders = await _unitOfWork.PurchaseOrderRepository.GetCountAsync(x => openOrderStatuses.Contains(x.StatusId)),
                LowStockItems = await _unitOfWork.StockBalanceRepository.GetCountAsync(x => x.Product!.MinimumStock > 0 && x.Quantity <= x.Product.MinimumStock),
                ActiveSuppliers = await _unitOfWork.SupplierRepository.GetCountAsync(x => x.StatusId == (int)SupplierStatusEnum.Active),
                ActiveProducts = await _unitOfWork.ProductRepository.GetCountAsync(x => x.IsActive),
                OpenOrdersValue = await _unitOfWork.PurchaseOrderRepository.GetAll(x => openOrderStatuses.Contains(x.StatusId)).SumAsync(x => x.TotalAmount),
                CurrencyCode = tenant?.Currency?.Code
            };

            return Response<DashboardSummaryDTO>.SuccessResponse(summary, _localizationService.GetLocalizedValue(TranslationKeysEnum.RetrievedSuccessfully));
        }
    }
}
