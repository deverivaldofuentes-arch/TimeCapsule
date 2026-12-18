using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TimeCapsule.Data;
using TimeCapsule.Models.Entities;
using TimeCapsule.Models.Enums;
using TimeCapsule.Models.ViewModels.Admin;
using TimeCapsule.Services.Identity;
using TimeCapsule.Services.Security;

namespace TimeCapsule.Controllers;

[Authorize(Roles = "Admin")]
[Route("Admin/Recovery")]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
/// <summary>
/// Controlador MVC que expone las operaciones HTTP del ámbito admin recovery y traduce los datos y resultados a vistas, redirecciones o respuestas HTTP.
/// </summary>
public sealed class AdminRecoveryController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IAccountRecoveryService _recoveryService;
    private readonly IAccountRecoveryPhoneProofService _phoneProofService;
    private readonly AccountRecoveryOptions _recoveryOptions;

    /// <summary>
    /// Ejecuta la operación AdminRecoveryController con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="db">Entrada utilizada por AdminRecoveryController.</param>
    /// <param name="recoveryService">Entrada utilizada por AdminRecoveryController.</param>
    /// <param name="phoneProofService">Entrada utilizada por AdminRecoveryController.</param>
    /// <param name="recoveryOptions">Entrada utilizada por AdminRecoveryController.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public AdminRecoveryController(
        ApplicationDbContext db,
        IAccountRecoveryService recoveryService,
        IAccountRecoveryPhoneProofService phoneProofService,
        IOptions<AccountRecoveryOptions> recoveryOptions)
    {
        _db = db;
        _recoveryService = recoveryService;
        _phoneProofService = phoneProofService;
        _recoveryOptions = recoveryOptions.Value;
    }

    [HttpGet]
    /// <summary>
    /// Obtiene y presenta la vista o colección principal. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="filter">Entrada utilizada por Index.</param>
    /// <param name="cancellationToken">Entrada utilizada por Index.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> Index(
        [FromQuery] AccountRecoveryAdminListViewModel filter,
        CancellationToken cancellationToken)
    {
        await _recoveryService.ExpireExpiredRequestsAsync(cancellationToken);
        var query = _db.AccountRecoveryRequests
            .AsNoTracking()
            .Include(r => r.RequestedUser)
            .Include(r => r.AssignedAdminUser)
            .Include(r => r.ReviewedByAdminUser)
            .AsQueryable();

        if (filter.StatusFilter.HasValue)
        {
            query = query.Where(request => request.Status == filter.StatusFilter.Value);
        }

        if (filter.FromDate.HasValue)
        {
            var from = new DateTimeOffset(
                filter.FromDate.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
            query = query.Where(request => request.RequestedAt >= from);
        }

        if (filter.ToDate.HasValue && filter.ToDate.Value < DateOnly.MaxValue)
        {
            var until = new DateTimeOffset(
                filter.ToDate.Value.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
            query = query.Where(request => request.RequestedAt < until);
        }

        var search = filter.Search?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            var normalizedSearch = search.ToLowerInvariant();
            var isRequestId = Guid.TryParse(search, out var requestId);
            query = query.Where(request =>
                (isRequestId && request.Id == requestId) ||
                (request.RequestedUser != null &&
                 ((request.RequestedUser.UserName != null &&
                   request.RequestedUser.UserName.ToLower().Contains(normalizedSearch)) ||
                  (request.RequestedUser.Email != null &&
                   request.RequestedUser.Email.ToLower().Contains(normalizedSearch)) ||
                  request.RequestedUser.DisplayName.ToLower().Contains(normalizedSearch))));
        }

        var requests = await query
            .OrderBy(request =>
                request.Status == AccountRecoveryStatus.Pending ||
                request.Status == AccountRecoveryStatus.ManualReview ? 0 : 1)
            .ThenByDescending(request => request.RequestedAt)
            .Take(200)
            .ToListAsync(cancellationToken);

        var requestIds = requests.Select(request => request.Id).ToArray();
        var codeStates = await _db.AccountRecoveryCodes
            .AsNoTracking()
            .Where(code =>
                code.ReservedByRequestId.HasValue &&
                requestIds.Contains(code.ReservedByRequestId.Value))
            .Select(code => new CodeStateSnapshot(
                code.ReservedByRequestId!.Value,
                code.ConsumedAt,
                code.RevokedAt))
            .ToDictionaryAsync(state => state.RequestId, cancellationToken);
        var challengeStates = await _db.AccountRecoveryVerificationChallenges
            .AsNoTracking()
            .Where(challenge => requestIds.Contains(challenge.RecoveryRequestId))
            .OrderByDescending(challenge => challenge.CreatedAt)
            .Select(challenge => new ChallengeStateSnapshot(
                challenge.RecoveryRequestId,
                challenge.CreatedAt,
                challenge.ExpiresAt,
                challenge.FailedAttempts,
                challenge.DeliveredAt,
                challenge.ConsumedAt,
                challenge.RevokedAt))
            .ToListAsync(cancellationToken);
        var latestChallenges = challengeStates
            .GroupBy(challenge => challenge.RequestId)
            .ToDictionary(
                group => group.Key,
                group => group.OrderByDescending(challenge => challenge.CreatedAt).First());
        var adminId = GetCurrentUserId();
        var listItems = requests
            .Select(request => ToListItem(
                request,
                codeStates.GetValueOrDefault(request.Id),
                latestChallenges.GetValueOrDefault(request.Id),
                adminId))
            .ToList();

        filter.Search = search;
        filter.Pending = listItems
            .Where(item =>
                item.Status == AccountRecoveryStatus.Pending ||
                item.Status == AccountRecoveryStatus.ManualReview)
            .ToList();
        filter.History = listItems
            .Where(item =>
                item.Status != AccountRecoveryStatus.Pending &&
                item.Status != AccountRecoveryStatus.ManualReview)
            .ToList();

        return View(filter);
    }

    [HttpGet("{id:guid}")]
    /// <summary>
    /// Obtiene y presenta los datos detallados de la entidad solicitada. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="id">Entrada utilizada por Details.</param>
    /// <param name="cancellationToken">Entrada utilizada por Details.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var request = await _db.AccountRecoveryRequests
            .Include(r => r.RequestedUser)
            .Include(r => r.AssignedAdminUser)
            .Include(r => r.ReviewedByAdminUser)
            .Include(r => r.AuditEvents)
                .ThenInclude(a => a.ActorUser)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

        if (request is null)
        {
            return NotFound();
        }

        if (!TryGetCurrentUserId(out var adminUserId))
        {
            return Challenge();
        }

        var viewedEvent = new AccountRecoveryAuditEvent
        {
            Id = Guid.NewGuid(),
            RecoveryRequestId = request.Id,
            TargetUserId = request.RequestedUserId,
            ActorUserId = adminUserId,
            Action = "Viewed",
            Outcome = "Success",
            OccurredAt = DateTimeOffset.UtcNow,
            IpHash = SecurityHash.Sha256(
                HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown"),
            Details = "Administrador consultó el detalle de la solicitud."
        };
        _db.AccountRecoveryAuditEvents.Add(viewedEvent);
        await _db.SaveChangesAsync(cancellationToken);

        var auditEvents = request.AuditEvents
            .Append(viewedEvent)
            .OrderByDescending(a => a.OccurredAt)
            .Select(a => new AccountRecoveryAdminAuditViewModel
            {
                Id = a.Id,
                Action = a.Action,
                Outcome = a.Outcome,
                OccurredAt = a.OccurredAt,
                Details = a.Details,
                ActorName = a.ActorUser?.DisplayName
            })
            .ToList();

        var user = request.RequestedUser;
        var reservedCode = await _db.AccountRecoveryCodes
            .AsNoTracking()
            .Where(code => code.ReservedByRequestId == request.Id)
            .Select(code => new { code.ConsumedAt, code.RevokedAt })
            .SingleOrDefaultAsync(cancellationToken);
        var activeChallenge = await _db.AccountRecoveryVerificationChallenges
            .AsNoTracking()
            .Where(challenge => challenge.RecoveryRequestId == request.Id)
            .OrderByDescending(challenge => challenge.CreatedAt)
            .Select(challenge => new
            {
                challenge.Id,
                challenge.CreatedAt,
                challenge.DeliveredAt,
                challenge.ExpiresAt,
                challenge.ConsumedAt,
                challenge.RevokedAt,
                challenge.FailedAttempts
            })
            .FirstOrDefaultAsync(cancellationToken);
        var now = DateTimeOffset.UtcNow;
        var resendAvailableAt = activeChallenge?.CreatedAt.AddSeconds(
            Math.Clamp(_recoveryOptions.VerificationCodeResendCooldownSeconds, 10, 300));
        var canIssueForRequestKind = request.RequestKind switch
        {
            AccountRecoveryRequestKind.PasswordRecovery =>
                request.Status == AccountRecoveryStatus.Approved &&
                (!request.PhoneProofVerifiedAt.HasValue ||
                 request.PasswordResetAuthorizationExpiresAt <= now),
            AccountRecoveryRequestKind.RecoveryCodeRenewal =>
                request.Status is AccountRecoveryStatus.Pending or AccountRecoveryStatus.ManualReview &&
                !request.PhoneProofVerifiedAt.HasValue,
            _ => false
        };
        var canIssuePhoneProof =
            !string.IsNullOrWhiteSpace(user?.PhoneNumber) &&
            canIssueForRequestKind &&
            request.TokenExpiresAt > now &&
            request.RequestedUserId != adminUserId &&
            (request.Status != AccountRecoveryStatus.ManualReview ||
             !request.AssignedAdminUserId.HasValue ||
             request.AssignedAdminUserId == adminUserId);

        return View(new AccountRecoveryAdminDetailsViewModel
        {
            Id = request.Id,
            FullName = user?.DisplayName ?? "Cuenta no disponible",
            UserName = user?.UserName ?? "No disponible",
            Email = user?.Email ?? "No disponible",
            MaskedPhone = string.IsNullOrWhiteSpace(user?.PhoneNumber)
                ? "No registrado"
                : SecurityHash.MaskPhone(user.PhoneNumber),
            VerifiedPhoneNumber = user?.PhoneNumberConfirmed == true ? user.PhoneNumber : null,
            PhoneNumberConfirmed = user?.PhoneNumberConfirmed == true,
            EmailConfirmed = user?.EmailConfirmed == true,
            AccountCreatedAt = user?.CreatedAt,
            LockoutEnd = user?.LockoutEnd,
            Status = request.Status,
            RequestKind = request.RequestKind,
            PhoneProofVerifiedAt = request.PhoneProofVerifiedAt,
            PasswordResetAuthorizationExpiresAt = request.PasswordResetAuthorizationExpiresAt,
            WhatsAppDeliveryStatus = request.WhatsAppDeliveryStatus,
            WhatsAppSentAt = request.WhatsAppSentAt,
            ActiveChallengeId = activeChallenge?.ConsumedAt is null &&
                activeChallenge?.RevokedAt is null
                    ? activeChallenge?.Id
                    : null,
            ActiveChallengeDelivered = activeChallenge?.DeliveredAt.HasValue == true &&
                activeChallenge?.ConsumedAt is null &&
                activeChallenge?.RevokedAt is null,
            ActiveChallengeCreatedAt = activeChallenge?.CreatedAt,
            ActiveChallengeExpiresAt = activeChallenge?.ExpiresAt,
            PhoneProofResendAvailableAt = canIssuePhoneProof && resendAvailableAt > now
                ? resendAvailableAt
                : null,
            ActiveChallengeFailedAttempts = activeChallenge?.FailedAttempts ?? 0,
            PhoneProofState = GetPhoneProofState(
                request.PhoneProofVerifiedAt,
                activeChallenge is null
                    ? null
                    : new ChallengeStateSnapshot(
                        request.Id,
                        activeChallenge.CreatedAt,
                        activeChallenge.ExpiresAt,
                        activeChallenge.FailedAttempts,
                        activeChallenge.DeliveredAt,
                        activeChallenge.ConsumedAt,
                        activeChallenge.RevokedAt)),
            AssignedAdminName = request.AssignedAdminUser?.DisplayName,
            ReviewedByName = request.ReviewedByAdminUser?.DisplayName,
            CurrentAdminIsAssignedAdmin = request.AssignedAdminUserId == adminUserId,
            CanApprove =
                request.TokenExpiresAt > now &&
                request.RequestedUserId != adminUserId &&
                request.Status is AccountRecoveryStatus.Pending or AccountRecoveryStatus.ManualReview &&
                (request.Status != AccountRecoveryStatus.ManualReview ||
                 request.AssignedAdminUserId != adminUserId) &&
                (request.RequestKind == AccountRecoveryRequestKind.PasswordRecovery
                    ? user is not null &&
                      reservedCode is { ConsumedAt: null, RevokedAt: null }
                    : request.RequestKind == AccountRecoveryRequestKind.RecoveryCodeRenewal &&
                      request.Status == AccountRecoveryStatus.ManualReview &&
                      user?.PhoneNumberConfirmed == true &&
                      request.PhoneProofVerifiedAt.HasValue),
            CanReject = request.Status is AccountRecoveryStatus.Pending or AccountRecoveryStatus.ManualReview &&
                request.RequestedUserId != adminUserId &&
                (request.Status != AccountRecoveryStatus.ManualReview ||
                 request.AssignedAdminUserId != adminUserId),
            CanManualReview = request.Status == AccountRecoveryStatus.Pending &&
                request.RequestedUserId != adminUserId,
            CanIssuePhoneProof = canIssuePhoneProof &&
                (activeChallenge is null ||
                 resendAvailableAt <= now),
            RecoveryCodeState = reservedCode is null
                ? "No disponible"
                : reservedCode.ConsumedAt.HasValue
                    ? "Consumido"
                    : reservedCode.RevokedAt.HasValue
                        ? "Revocado"
                        : "Reservado",
            RequestedAt = request.RequestedAt,
            UpdatedAt = request.UpdatedAt,
            ApprovedAt = request.ApprovedAt,
            RejectedAt = request.RejectedAt,
            TokenExpiresAt = request.TokenExpiresAt,
            ReviewJustification = request.ReviewJustification,
            RejectionReason = request.RejectionReason,
            AuditEvents = auditEvents
        });
    }

    [HttpPost("{id:guid}/Approve")]
    [ValidateAntiForgeryToken]
    /// <summary>
    /// Aprueba la solicitud y registra el estado requerido. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="id">Entrada utilizada por Approve.</param>
    /// <param name="justification">Entrada utilizada por Approve.</param>
    /// <param name="cancellationToken">Entrada utilizada por Approve.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> Approve(
        Guid id,
        string? justification,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var adminUserId))
        {
            return Challenge();
        }

        var requestKind = await _db.AccountRecoveryRequests
            .Where(request => request.Id == id)
            .Select(request => request.RequestKind)
            .SingleOrDefaultAsync(cancellationToken);
        var result = requestKind == AccountRecoveryRequestKind.RecoveryCodeRenewal
            ? await _recoveryService.ApproveCodeRenewalAsync(
                id,
                adminUserId,
                justification ?? string.Empty,
                cancellationToken)
            : await _recoveryService.ApproveAsync(
                id,
                adminUserId,
                justification ?? string.Empty,
                cancellationToken);

        TempData[result.Succeeded ? "ToastSuccess" : "ToastError"] =
            result.Succeeded
                ? requestKind == AccountRecoveryRequestKind.PasswordRecovery
                    ? "Solicitud aprobada. El administrador debe enviar el OTP para habilitar el formulario de nueva contraseña."
                    : "Solicitud aprobada. Los nuevos códigos solo se mostrarán en esta respuesta."
                : result.ErrorMessage ?? "No fue posible aprobar la solicitud.";

        if (result.Succeeded)
        {
            if (requestKind == AccountRecoveryRequestKind.PasswordRecovery)
            {
                return RedirectToAction(nameof(Details), new { id });
            }

            var user = await _db.AccountRecoveryRequests
                .Where(request => request.Id == id)
                .Select(request => request.RequestedUser)
                .SingleAsync(cancellationToken);
            if (user is null)
            {
                return NotFound();
            }

            return View("OneTimeSecret", new AdminOneTimeSecretViewModel
            {
                RequestId = id,
                RecipientName = user.DisplayName,
                VerifiedPhoneNumber = user.PhoneNumber ?? string.Empty,
                RecoveryCodes = result.RecoveryCodes ?? []
            });
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("{id:guid}/IssuePhoneProof")]
    [ValidateAntiForgeryToken]
    /// <summary>
    /// Emite una prueba telefónica para la solicitud indicada según las reglas de autorización. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="id">Entrada utilizada por IssuePhoneProof.</param>
    /// <param name="cancellationToken">Entrada utilizada por IssuePhoneProof.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> IssuePhoneProof(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var adminUserId))
        {
            return Challenge();
        }

        var result = await _phoneProofService.IssueAsync(id, adminUserId, cancellationToken);
        if (!result.Succeeded || result.ChallengeId is null ||
            result.VerificationCode is null || result.ExpiresAt is null)
        {
            TempData["ToastError"] = result.ErrorMessage ?? "No fue posible emitir el código.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var request = await _db.AccountRecoveryRequests
            .Include(item => item.RequestedUser)
            .SingleAsync(item => item.Id == id, cancellationToken);
        if (request.RequestedUser is null)
        {
            return NotFound();
        }

        return View("PhoneProofCode", new AdminPhoneProofCodeViewModel
        {
            RequestId = id,
            ChallengeId = result.ChallengeId.Value,
            RecipientName = request.RequestedUser.DisplayName,
            RecipientPhoneNumber = request.RequestedUser.PhoneNumber ?? string.Empty,
            VerificationCode = result.VerificationCode,
            ExpiresAt = result.ExpiresAt.Value
        });
    }

    [HttpPost("{id:guid}/PhoneProofDelivered")]
    [ValidateAntiForgeryToken]
    /// <summary>
    /// Ejecuta la operación PhoneProofDelivered con las entradas indicadas y aplica las reglas de validación y autorización de la implementación. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="id">Entrada utilizada por PhoneProofDelivered.</param>
    /// <param name="challengeId">Entrada utilizada por PhoneProofDelivered.</param>
    /// <param name="cancellationToken">Entrada utilizada por PhoneProofDelivered.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> PhoneProofDelivered(
        Guid id,
        Guid challengeId,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var adminUserId))
        {
            return Challenge();
        }

        var result = await _phoneProofService.MarkDeliveredAsync(
            id,
            challengeId,
            adminUserId,
            cancellationToken);
        TempData[result.Succeeded ? "ToastSuccess" : "ToastError"] =
            result.Succeeded
                ? "Se registró el envío manual del código de verificación."
                : result.ErrorMessage ?? "No fue posible registrar el envío.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("{id:guid}/SecretDelivered")]
    [ValidateAntiForgeryToken]
    /// <summary>
    /// Marca el secreto de recuperación como entregado tras validar el contexto. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="id">Entrada utilizada por SecretDelivered.</param>
    /// <param name="cancellationToken">Entrada utilizada por SecretDelivered.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> SecretDelivered(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var adminUserId))
        {
            return Challenge();
        }

        var result = await _recoveryService.MarkSecretDeliveredAsync(
            id,
            adminUserId,
            cancellationToken);
        TempData[result.Succeeded ? "ToastSuccess" : "ToastError"] =
            result.Succeeded
                ? "Se registró la entrega manual del secreto."
                : result.ErrorMessage ?? "No fue posible registrar la entrega.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("{id:guid}/ManualReview")]
    [ValidateAntiForgeryToken]
    /// <summary>
    /// Envía la solicitud al flujo de revisión manual. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="id">Entrada utilizada por ManualReview.</param>
    /// <param name="justification">Entrada utilizada por ManualReview.</param>
    /// <param name="cancellationToken">Entrada utilizada por ManualReview.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> ManualReview(
        Guid id,
        string? justification,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var adminUserId))
        {
            return Challenge();
        }

        var result = await _recoveryService.MarkForManualReviewAsync(
            id,
            adminUserId,
            justification ?? string.Empty,
            cancellationToken);

        TempData[result.Succeeded ? "ToastSuccess" : "ToastError"] =
            result.Succeeded
                ? "La solicitud requiere revisión de un segundo administrador."
                : result.ErrorMessage ?? "No fue posible derivar la solicitud.";

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("{id:guid}/Reject")]
    [ValidateAntiForgeryToken]
    /// <summary>
    /// Rechaza la solicitud y registra el estado requerido. Valida el estado del modelo o la identidad cuando corresponde y delega la operación a la dependencia del controlador.
    /// </summary>
    /// <param name="id">Entrada utilizada por Reject.</param>
    /// <param name="reason">Entrada utilizada por Reject.</param>
    /// <param name="cancellationToken">Entrada utilizada por Reject.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public async Task<IActionResult> Reject(
        Guid id,
        string? reason,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var adminUserId))
        {
            return Challenge();
        }

        var result = await _recoveryService.RejectAsync(
            id,
            adminUserId,
            reason ?? string.Empty,
            cancellationToken);

        TempData[result.Succeeded ? "ToastSuccess" : "ToastError"] =
            result.Succeeded
                ? "Solicitud rechazada."
                : result.ErrorMessage ?? "No fue posible rechazar la solicitud.";

        return RedirectToAction(nameof(Details), new { id });
    }

    private AccountRecoveryAdminListItemViewModel ToListItem(
        AccountRecoveryRequest request,
        CodeStateSnapshot? codeState,
        ChallengeStateSnapshot? challengeState,
        Guid? adminId)
    {
        var user = request.RequestedUser;
        var phone = user?.PhoneNumber;

        return new AccountRecoveryAdminListItemViewModel
        {
            Id = request.Id,
            AccountLabel = user is null
                ? "Cuenta no disponible"
                : $"{user.DisplayName} · {user.UserName} · {(string.IsNullOrWhiteSpace(user.Email) ? "correo no disponible" : MaskEmail(user.Email))}",
            MaskedPhone = !string.IsNullOrWhiteSpace(phone)
                ? SecurityHash.MaskPhone(phone!)
                : "No registrado",
            RequestKind = request.RequestKind,
            Status = request.Status,
            RecoveryCodeState = GetRecoveryCodeState(request, codeState),
            PhoneNumberConfirmed = user?.PhoneNumberConfirmed == true,
            PhoneProofState = GetPhoneProofState(request.PhoneProofVerifiedAt, challengeState),
            RequestedAt = request.RequestedAt,
            UpdatedAt = request.UpdatedAt,
            AssignedAdminName = request.AssignedAdminUserId == adminId
                ? "Asignada a ti"
                : request.AssignedAdminUser?.DisplayName,
            ReviewedByName = request.ReviewedByAdminUser?.DisplayName
        };
    }

    private static string GetRecoveryCodeState(
        AccountRecoveryRequest request,
        CodeStateSnapshot? codeState)
    {
        if (request.RequestKind == AccountRecoveryRequestKind.RecoveryCodeRenewal)
        {
            return "No aplica";
        }

        if (request.Status is AccountRecoveryStatus.Rejected or
            AccountRecoveryStatus.Expired or AccountRecoveryStatus.Cancelled)
        {
            return "Reserva liberada";
        }

        return codeState is null
            ? "No disponible"
            : codeState.ConsumedAt.HasValue
                ? "Consumido"
                : codeState.RevokedAt.HasValue
                    ? "Revocado"
                    : "Reservado";
    }

    private static string GetPhoneProofState(
        DateTimeOffset? verifiedAt,
        ChallengeStateSnapshot? challenge)
    {
        if (verifiedAt.HasValue)
        {
            return "Validado";
        }

        if (challenge is null)
        {
            return "No generado";
        }

        if (challenge.ExpiresAt <= DateTimeOffset.UtcNow)
        {
            return "Expirado";
        }

        if (challenge.ConsumedAt.HasValue)
        {
            return "Consumido";
        }

        if (challenge.RevokedAt.HasValue)
        {
            return challenge.FailedAttempts >= 5 ? "Bloqueado" : "Revocado";
        }

        if (!challenge.DeliveredAt.HasValue)
        {
            return "Pendiente de envío";
        }

        return challenge.FailedAttempts > 0
            ? $"Pendiente ({challenge.FailedAttempts}/5 intentos fallidos)"
            : "Pendiente de validación";
    }

    private sealed record CodeStateSnapshot(
        Guid RequestId,
        DateTimeOffset? ConsumedAt,
        DateTimeOffset? RevokedAt);

    private sealed record ChallengeStateSnapshot(
        Guid RequestId,
        DateTimeOffset CreatedAt,
        DateTimeOffset ExpiresAt,
        int FailedAttempts,
        DateTimeOffset? DeliveredAt,
        DateTimeOffset? ConsumedAt,
        DateTimeOffset? RevokedAt);

    private static string MaskEmail(string email)
    {
        var at = email.IndexOf('@');
        if (at <= 1)
        {
            return "***";
        }

        var domainStart = at + 1;
        var domain = email[domainStart..];
        return $"{email[..1]}***@{domain}";
    }

    private bool TryGetCurrentUserId(out Guid userId)
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(raw, out userId);
    }

    private Guid? GetCurrentUserId() =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
            ? userId
            : null;
}
