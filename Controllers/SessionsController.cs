using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

// Programı listeler; oturum ekleme, güncelleme, silme ve üye kayıt isteklerini servislere iletir.
[ApiController]
[Route("api/sessions")]
public class SessionsController(SessionService service, SessionRegistrationService registrations) : ControllerBase
{
    [HttpGet("getTodaySessions")]
    public ActionResult<IReadOnlyList<TodaySessionDto>> GetToday()
    {
        return Ok(service.GetToday());
    }

    [HttpGet("getSessions")]
    // from/to verilirse tarih aralığı döner (ör. haftalık takvim: ?from=2026-12-14&to=2026-12-20).
    public ActionResult<IReadOnlyList<SessionDto>> GetSessions([FromQuery] DateOnly? date, [FromQuery] int? roomId,
        [FromQuery] DateOnly? from, [FromQuery] DateOnly? to)
        => Ok(service.GetSessions(date, roomId, from, to));

    [HttpGet("getSessionById/{id:int}")]
    public ActionResult<SessionDto> GetById(int id)
    {
        return Ok(service.GetById(id));
    }

    [HttpPost("createSession")]
    public ActionResult<SessionDto> Create(SessionRequest request)
    {
        var session = service.Create(request);
        // 201 yanıtının Location başlığı, yeni oturumun okunabileceği adresi gösterir.
        return CreatedAtAction(nameof(GetById), new { id = session.Id }, session);
    }

    [HttpPut("updateSession/{id:int}")]
    public ActionResult<SessionDto> Update(int id, SessionRequest request)
    {
        return Ok(service.Update(id, request));
    }

    // Oturuma kayıtlı üye varsa 409 Conflict döner.
    [HttpDelete("deleteSession/{id:int}")]
    public IActionResult Delete(int id)
    {
        service.Delete(id);
        return NoContent();
    }

    [HttpGet("getSessionMembers/{id:int}")]
    public ActionResult<SessionMembersDto> GetMembers(int id) => Ok(registrations.GetSessionMembers(id));

    [HttpPost("addSessionMember/{id:int}")]
    public ActionResult<SessionMembersDto> AddMember(int id, SessionMemberRequest request)
        => Ok(registrations.AddMember(id, request));

    // Yalnızca üye–oturum eşleşmesi silinir; güncel katılımcı listesi döner.
    [HttpDelete("removeSessionMember/{sessionId:int}/{memberId:int}")]
    public ActionResult<SessionMembersDto> RemoveMember(int sessionId, int memberId)
        => Ok(registrations.RemoveMember(sessionId, memberId));
}
