using System.ComponentModel.DataAnnotations;
using StudioManagement.DTOs;
using StudioManagement.Models;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

// Üyelerin belirli oturumlara kaydını yönetir.
// Yanlış kayıt kaldırılırken yalnızca eşleşme silinir; üye, oturum ve diğer kayıtlar korunur.
public class SessionRegistrationService(IStudioRepository repository, SessionService sessions, MemberService members)
{
    public SessionMembersDto GetSessionMembers(int sessionId)
    {
        sessions.GetById(sessionId);
        var memberIds = repository.GetSessionRegistrations(sessionId: sessionId).Select(x => x.MemberId).ToHashSet();
        var list = repository.GetMembers().Where(x => memberIds.Contains(x.Id))
            .Select(x => new MemberDto(x.Id, x.Name)).ToArray();
        return new SessionMembersDto(sessionId, list);
    }

    public SessionMembersDto AddMember(int sessionId, SessionMemberRequest request)
    {
        sessions.GetById(sessionId);
        if (repository.GetMember(request.MemberId) is null)
            throw new ValidationException("Seçilen üye mevcut değil.");
        if (repository.GetSessionRegistrations(sessionId, request.MemberId).Count > 0)
            throw new ConflictException("Bu üye zaten bu oturuma kayıtlı.");
        repository.AddSessionRegistration(new SessionRegistration(sessionId, request.MemberId));
        return GetSessionMembers(sessionId);
    }

    public SessionMembersDto RemoveMember(int sessionId, int memberId)
    {
        sessions.GetById(sessionId);
        members.GetRequiredMember(memberId);
        if (repository.GetSessionRegistrations(sessionId, memberId).Count == 0)
            throw new KeyNotFoundException("Bu üye bu oturuma kayıtlı değil.");
        repository.RemoveSessionRegistration(sessionId, memberId);
        return GetSessionMembers(sessionId);
    }

    // Üyenin kayıtlı olduğu oturumlar, tarih sırasıyla.
    public IReadOnlyList<SessionDto> GetMemberSessions(int memberId)
    {
        members.GetRequiredMember(memberId);
        return repository.GetSessionRegistrations(memberId: memberId)
            .Select(x => sessions.GetById(x.SessionId))
            .OrderBy(x => x.Date).ThenBy(x => x.Time).ToArray();
    }
}
