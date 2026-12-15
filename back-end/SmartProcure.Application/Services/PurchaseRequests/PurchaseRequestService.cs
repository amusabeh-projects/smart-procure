using SmartProcure.Application.Interfaces.Common;
using SmartProcure.Application.Interfaces.Email;
using SmartProcure.Application.Interfaces.Files;
using SmartProcure.Application.Interfaces.PurchaseRequests;
using SmartProcure.Application.Shared;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.DTOs.Common;
using SmartProcure.Domain.DTOs.PurchaseRequestDTOs;
using SmartProcure.Domain.Entities;
using SmartProcure.Domain.Enums.Lookups;
using SmartProcure.Infrastructure.Interfaces.Common;
using SmartProcure.Infrastructure.Interfaces.Security;
using SmartProcure.Shared.Enums;
using SmartProcure.Shared.Extensions;
using Mapster;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;

namespace SmartProcure.Application.Services.PurchaseRequests
{
    public class PurchaseRequestService : IPurchaseRequestService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILocalizationService _localizationService;
        private readonly ICurrentUserService _currentUserService;
        private readonly IFileHandlerService _fileHandlerService;
        private readonly IEmailService _emailService;
        private readonly IConfiguration _configuration;

        public PurchaseRequestService(
            IUnitOfWork unitOfWork,
            ILocalizationService localizationService,
            ICurrentUserService currentUserService,
            IFileHandlerService fileHandlerService,
            IEmailService emailService,
            IConfiguration configuration
            )
        {
            _unitOfWork = unitOfWork;
            _localizationService = localizationService;
            _currentUserService = currentUserService;
            _fileHandlerService = fileHandlerService;
            _emailService = emailService;
            _configuration = configuration;
        }

        #region Methods
        public async Task<Response<PagedResponseDTO<PurchaseRequestDTO>>> GetAll(BaseFilter baseFilter)
        {
            // Requesters only ever see their own requests.
            var onlyMine = baseFilter.IsMine == true || IsRequesterOnly;
            var userId = _currentUserService.UserId;

            var items = await _unitOfWork.PurchaseRequestRepository.GetAllWithPaginationAsync(
                baseFilter.PageNumber,
                baseFilter.PageSize,
                predicate: x =>
                    (!onlyMine || x.RequesterId == userId) &&
                    (!baseFilter.StatusId.HasValue || x.StatusId == baseFilter.StatusId) &&
                    (!baseFilter.BranchId.HasValue || x.BranchId == baseFilter.BranchId) &&
                    (!baseFilter.DepartmentId.HasValue || x.DepartmentId == baseFilter.DepartmentId) &&
                    (!baseFilter.FromDate.HasValue || x.CreatedAt >= baseFilter.FromDate) &&
                    (!baseFilter.ToDate.HasValue || x.CreatedAt < baseFilter.ToDate.Value.AddDays(1)) &&
                    (string.IsNullOrEmpty(baseFilter.SearchText) ||
                        x.Number.Contains(baseFilter.SearchText) ||
                        (x.Justification != null && x.Justification.Contains(baseFilter.SearchText))),
                orderBy: q => q.OrderByDescending(x => x.Id),
                includes: x => x
                    .Include(x => x.Requester)
                    .Include(x => x.Branch)
                    .Include(x => x.Department)
                    .Include(x => x.Priority)
                    .Include(x => x.Status)
                    .Include(x => x.Lines));

            var itemsDto = items.PagedResult.Adapt<List<PurchaseRequestDTO>>();

            return Response<PagedResponseDTO<PurchaseRequestDTO>>.SuccessResponse(
                new PagedResponseDTO<PurchaseRequestDTO> { Records = itemsDto, Count = items.TotalCount },
                _localizationService.GetLocalizedValue(TranslationKeysEnum.RetrievedSuccessfully));
        }

        public async Task<Response<PurchaseRequestDTO>> GetById(int id)
        {
            var entity = await _unitOfWork.PurchaseRequestRepository.GetByIdAsync(id, DetailIncludes);

            if (entity == null || !CanView(entity))
                return NotFoundResponse();

            return Response<PurchaseRequestDTO>.SuccessResponse(entity.Adapt<PurchaseRequestDTO>(), _localizationService.GetLocalizedValue(TranslationKeysEnum.RetrievedSuccessfully));
        }

        public async Task<Response<PurchaseRequestDTO>> Create(PurchaseRequestDTO dto)
        {
            var lines = await ReadLines(dto);
            if (lines == null)
                return Response<PurchaseRequestDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.NoLines));

            using var transaction = _unitOfWork.BeginTransaction();
            try
            {
                var last = await _unitOfWork.PurchaseRequestRepository.GetFirstOrDefaultAsync(x => true, orderBy: q => q.OrderByDescending(x => x.Id));

                var entity = new PurchaseRequest
                {
                    Number = DocumentNumber.Next(DocumentNumber.PurchaseRequest, last?.Number),
                    RequesterId = _currentUserService.UserId,
                    BranchId = dto.BranchId,
                    DepartmentId = dto.DepartmentId,
                    PriorityId = dto.PriorityId == 0 ? (int)RequestPriorityEnum.Normal : dto.PriorityId,
                    StatusId = (int)RequestStatusEnum.Draft,
                    RequiredDate = dto.RequiredDate,
                    Justification = dto.Justification,
                    Lines = lines
                };

                await _unitOfWork.PurchaseRequestRepository.AddAsync(entity);
                await _unitOfWork.SaveChangesAsync();

                if (!await HandleNewAttachments(dto, entity.Id))
                {
                    await transaction.RollbackAsync();
                    return UploadFailedResponse();
                }

                await _unitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                return Response<PurchaseRequestDTO>.SuccessResponse(
                    entity.Adapt<PurchaseRequestDTO>(),
                    _localizationService.GetLocalizedValue(TranslationKeysEnum.AddedSuccessfully));
            }
            catch
            {
                await transaction.RollbackAsync();
                return FailureResponse();
            }
        }

        public async Task<Response<PurchaseRequestDTO>> Update(PurchaseRequestDTO dto)
        {
            var entity = await _unitOfWork.PurchaseRequestRepository.GetByIdAsync(dto.Id, x => x.Include(x => x.Lines).Include(x => x.Attachments));

            if (entity == null || !CanView(entity))
                return NotFoundResponse();

            if (!CanEdit(entity))
                return Response<PurchaseRequestDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.OnlyDraftCanBeEdited));

            var lines = await ReadLines(dto);
            if (lines == null)
                return Response<PurchaseRequestDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.NoLines));

            using var transaction = _unitOfWork.BeginTransaction();
            try
            {
                entity.BranchId = dto.BranchId;
                entity.DepartmentId = dto.DepartmentId;
                entity.PriorityId = dto.PriorityId == 0 ? entity.PriorityId : dto.PriorityId;
                entity.RequiredDate = dto.RequiredDate;
                entity.Justification = dto.Justification;

                _unitOfWork.PurchaseRequestLineRepository.DeleteRange(entity.Lines.ToList());
                foreach (var line in lines)
                {
                    line.PurchaseRequestId = entity.Id;
                    await _unitOfWork.PurchaseRequestLineRepository.AddAsync(line);
                }

                var pathsToDelete = HandleDeletedAttachments(dto, entity);

                if (!await HandleNewAttachments(dto, entity.Id))
                {
                    await transaction.RollbackAsync();
                    return UploadFailedResponse();
                }

                await _unitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                await CleanupFiles(pathsToDelete);

                return await GetByIdWithMessage(entity.Id, TranslationKeysEnum.UpdatedSuccessfully);
            }
            catch
            {
                await transaction.RollbackAsync();
                return FailureResponse();
            }
        }

        public async Task<Response<bool>> Delete(int id)
        {
            var entity = await _unitOfWork.PurchaseRequestRepository.GetByIdAsync(id, x => x.Include(x => x.Attachments));

            if (entity == null || !CanView(entity))
                return Response<bool>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.NotFound));

            if (entity.StatusId != (int)RequestStatusEnum.Draft || !CanEdit(entity))
                return Response<bool>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.OnlyDraftCanBeEdited));

            var paths = entity.Attachments.Select(x => x.Path).ToList();
            _unitOfWork.PurchaseRequestRepository.Delete(id);
            await _unitOfWork.SaveChangesAsync();
            await CleanupFiles(paths);

            return Response<bool>.SuccessResponse(true, _localizationService.GetLocalizedValue(TranslationKeysEnum.DeletedSuccessfully));
        }

        /// <summary>
        /// Draft/Rejected → Submitted (requester), Submitted → Approved/Rejected (approver, not on their own request),
        /// Draft/Submitted/Approved → Cancelled (requester or admin). Ordered is set when a purchase order is raised.
        /// </summary>
        public async Task<Response<PurchaseRequestDTO>> UpdateStatus(UpdateStatusDTO dto)
        {
            var entity = await _unitOfWork.PurchaseRequestRepository.GetByIdAsync(dto.Id, x => x.Include(x => x.Requester).Include(x => x.Lines));

            if (entity == null || !CanView(entity))
                return NotFoundResponse();

            var from = (RequestStatusEnum)entity.StatusId;
            var to = (RequestStatusEnum)dto.StatusId;
            var isOwnRequest = entity.RequesterId == _currentUserService.UserId;
            var role = (RoleEnum)_currentUserService.RoleId;
            var isAdmin = role is RoleEnum.Owner or RoleEnum.Admin;

            var allowed = to switch
            {
                RequestStatusEnum.Submitted => from is RequestStatusEnum.Draft or RequestStatusEnum.Rejected && (isOwnRequest || isAdmin),
                RequestStatusEnum.Approved or RequestStatusEnum.Rejected => from == RequestStatusEnum.Submitted
                    && (role is RoleEnum.Owner || ((role is RoleEnum.Admin or RoleEnum.Approver) && !isOwnRequest)),
                RequestStatusEnum.Cancelled => from is RequestStatusEnum.Draft or RequestStatusEnum.Submitted or RequestStatusEnum.Approved && (isOwnRequest || isAdmin),
                _ => false
            };

            if (!allowed)
                return Response<PurchaseRequestDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.InvalidStatusTransition));

            if (to == RequestStatusEnum.Submitted && !entity.Lines.Any())
                return Response<PurchaseRequestDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.NoLines));

            if (to == RequestStatusEnum.Rejected && string.IsNullOrWhiteSpace(dto.Reason))
                return Response<PurchaseRequestDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.ReasonRequired));

            entity.StatusId = dto.StatusId;
            entity.StatusReason = dto.Reason;

            if (to == RequestStatusEnum.Submitted)
                entity.SubmittedAt = DateTime.UtcNow;

            if (to is RequestStatusEnum.Approved or RequestStatusEnum.Rejected)
            {
                entity.ApprovedById = _currentUserService.UserId;
                entity.ApprovedAt = DateTime.UtcNow;
            }

            _unitOfWork.PurchaseRequestRepository.Update(entity);
            await _unitOfWork.SaveChangesAsync();

            if (to is RequestStatusEnum.Approved or RequestStatusEnum.Rejected)
                await SendDecisionEmail(entity, to == RequestStatusEnum.Approved ? "Approved" : "Rejected");

            return await GetByIdWithMessage(entity.Id, TranslationKeysEnum.UpdatedSuccessfully);
        }
        #endregion

        #region Helpers
        private static Func<IQueryable<PurchaseRequest>, IIncludableQueryable<PurchaseRequest, object>> DetailIncludes => x => x
            .Include(x => x.Requester)
            .Include(x => x.ApprovedBy)
            .Include(x => x.Branch)
            .Include(x => x.Department)
            .Include(x => x.Priority)
            .Include(x => x.Status)
            .Include(x => x.Attachments)
            .Include(x => x.Lines)
                .ThenInclude(x => x.Product);

        private bool IsRequesterOnly => _currentUserService.RoleId == (int)RoleEnum.Requester;

        private bool CanView(PurchaseRequest entity)
            => !IsRequesterOnly || entity.RequesterId == _currentUserService.UserId;

        private bool CanEdit(PurchaseRequest entity)
            => entity.StatusId is (int)RequestStatusEnum.Draft or (int)RequestStatusEnum.Rejected
               && (entity.RequesterId == _currentUserService.UserId
                   || _currentUserService.RoleId is (int)RoleEnum.Owner or (int)RoleEnum.Admin);

        /// <summary>Lines arrive as JSON text in the multipart form. Returns null when there are none or one is invalid.</summary>
        private async Task<List<PurchaseRequestLine>?> ReadLines(PurchaseRequestDTO dto)
        {
            var dtoLines = !string.IsNullOrEmpty(dto.LinesJson)
                ? JsonConvert.DeserializeObject<List<PurchaseRequestLineDTO>>(dto.LinesJson) ?? new()
                : dto.Lines;

            if (dtoLines.Count == 0 || dtoLines.Any(l => l.Quantity <= 0 || l.EstimatedUnitPrice < 0))
                return null;

            var productIds = dtoLines.Select(l => l.ProductId).Distinct().ToList();
            var found = await _unitOfWork.ProductRepository.GetCountAsync(x => productIds.Contains(x.Id));
            if (found != productIds.Count)
                return null;

            return dtoLines.Select(l => new PurchaseRequestLine
            {
                ProductId = l.ProductId,
                Quantity = l.Quantity,
                EstimatedUnitPrice = l.EstimatedUnitPrice,
                Notes = l.Notes
            }).ToList();
        }

        private List<string> HandleDeletedAttachments(PurchaseRequestDTO dto, PurchaseRequest entity)
        {
            if (dto.DeletedAttachmentIds == null || !dto.DeletedAttachmentIds.Any())
                return new List<string>();

            var attachments = entity.Attachments.Where(x => dto.DeletedAttachmentIds.Contains(x.Id)).ToList();
            _unitOfWork.PurchaseRequestAttachmentRepository.DeleteRange(attachments);

            return attachments.Select(x => x.Path).ToList();
        }

        private async Task<bool> HandleNewAttachments(PurchaseRequestDTO dto, int purchaseRequestId)
        {
            if (dto.Files == null || !dto.Files.Any())
                return true;

            var (success, newAttachments) = await _fileHandlerService.AddFilesAsync(
                dto.Files,
                file => new PurchaseRequestAttachment
                {
                    Name = file.FileName,
                    Path = file.FileUrl,
                    PurchaseRequestId = purchaseRequestId
                }, ConfigurationManager.GetValue(ConfigurationKeysEnum.PurchaseRequestPath));

            if (!success)
                return false;

            await _unitOfWork.PurchaseRequestAttachmentRepository.AddRangeAsync(newAttachments);
            return true;
        }

        private async Task CleanupFiles(List<string> paths)
        {
            if (paths == null || !paths.Any())
                return;

            await _fileHandlerService.DeleteFilesAsync(paths, ConfigurationManager.GetValue(ConfigurationKeysEnum.PurchaseRequestPath));
        }

        private async Task SendDecisionEmail(PurchaseRequest entity, string templateKey)
        {
            if (entity.Requester == null)
                return;

            try
            {
                var values = new Dictionary<string, string>
                {
                    { "UserName", entity.Requester.FullName },
                    { "Number", entity.Number },
                    { "Reason", entity.StatusReason ?? "-" },
                    { "Link", $"{_configuration[ConfigurationKeysEnum.ClientUrl]}/admin/purchase-requests/details/{entity.Id}" }
                };

                var subject = EmailTemplateHelper.ReplacePlaceholders(_configuration[$"EmailContext:PurchaseRequest:{templateKey}:Subject"], values);
                var body = EmailTemplateHelper.ReplacePlaceholders(_configuration[$"EmailContext:PurchaseRequest:{templateKey}:Body"], values);
                await _emailService.SendAsync(entity.Requester.Email, subject, body);
            }
            catch
            {
                // The decision is saved; a mail outage must not undo it.
            }
        }

        private async Task<Response<PurchaseRequestDTO>> GetByIdWithMessage(int id, string key)
        {
            var response = await GetById(id);
            response.Message = _localizationService.GetLocalizedValue(key);
            return response;
        }

        private Response<PurchaseRequestDTO> NotFoundResponse()
            => Response<PurchaseRequestDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.NotFound));

        private Response<PurchaseRequestDTO> UploadFailedResponse()
            => Response<PurchaseRequestDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.FailedUploadAttachment));

        private Response<PurchaseRequestDTO> FailureResponse()
            => Response<PurchaseRequestDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.InputError));
        #endregion
    }
}
