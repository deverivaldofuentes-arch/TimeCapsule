using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TimeCapsule.Data;
using TimeCapsule.Models.Enums;
using TimeCapsule.Models.ViewModels.Admin;
using TimeCapsule.Services.Identity;
using TimeCapsule.Services.Security;

namespace TimeCapsule.Controllers;

[Authorize(Roles = "Admin")]
[Route("Admin/Recovery")]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class AdminRecoveryController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IAccountRecoveryService _recoveryService;

    public AdminRecoveryController(
        ApplicationDbContext db,
        IAccountRecoveryService recoveryService)
    {
        _db = db;
        _recoveryService = recoveryService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        await _recoveryService.ExpireExpiredRequestsAsync(cancellationToken);
        var requests = await _db.AccountRecoveryRequests
            .Include(r => r.RequestedUser)
            .Include(r => r.AssignedAdminUser)
            .Include(r => r.ReviewedByAdminUser)
            .OrderBy(r =>
                r.Status == AccountRecoveryStatus.Pending ||
                r.Status == AccountRecoveryStatus.ManualReview ? 0 : 1)
            .ThenByDescending(r => r.RequestedAt)
            .Take(200)
            .ToListAsync(cancellationToken);

        var pending = requests
            .Where(r =>
                r.Status == AccountRecoveryStatus.Pending ||
                r.Status == AccountRecoveryStatus.ManualReview)
            .Select(ToListItem)
            .ToList();

        var history = requests
            .Where(r =>
                r.Status != AccountRecoveryStatus.Pending &&
                r.Status != AccountRecoveryStatus.ManualReview)
            .Select(ToListItem)
            .ToList();

        return View(new AccountRecoveryAdminListViewModel
        {
            Pending = pending,
            History = history
        });
    }

    [HttpGet("{id:guid}")]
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

        var auditEvents = request.AuditEvents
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

        return View(new AccountRecoveryAdminDetailsViewModel
        {
            Id = request.Id,
            FullName = user?.DisplayName ?? "Cuenta no disponible",
            UserName = user?.UserName ?? "No disponible",
            Email = user?.Email ?? "No disponible",
            MaskedPhone = string.IsNullOrWhiteSpace(user?.PhoneNumber)
                ? "No registrado"
                : SecurityHash.MaskPhone(user.PhoneNumber),
            PhoneNumberConfirmed = user?.PhoneNumberConfirmed == true,
            EmailConfirmed = user?.EmailConfirmed == true,
            AccountCreatedAt = user?.CreatedAt,
            LockoutEnd = user?.LockoutEnd,
            Status = request.Status,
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
    public async Task<IActionResult> Approve(
        Guid id,
        string? justification,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var adminUserId))
        {
            return Challenge();
        }

        var result = await _recoveryService.ApproveAsync(
            id,
            adminUserId,
            justification ?? string.Empty,
            cancellationToken);

        TempData[result.Succeeded ? "ToastSuccess" : "ToastError"] =
            result.Succeeded
                ? "Solicitud aprobada. La persona deberá usar la credencial que recibió al solicitarla."
                : result.ErrorMessage ?? "No fue posible aprobar la solicitud.";

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("{id:guid}/ManualReview")]
    [ValidateAntiForgeryToken]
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
        Models.Entities.AccountRecoveryRequest request)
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
            Status = request.Status,
            RequestedAt = request.RequestedAt,
            UpdatedAt = request.UpdatedAt,
            AssignedAdminName = request.AssignedAdminUser?.DisplayName,
            ReviewedByName = request.ReviewedByAdminUser?.DisplayName
        };
    }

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
}
