using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

// Üye, ders kaydı ve aidat isteklerini ilgili servislere yönlendirir.
[ApiController]
[Route("api/members")]
public class MembersController(
    MemberService members,
    MemberLessonService lessons,
    MembershipFeeService fees,
    SessionRegistrationService registrations) : ControllerBase
{
    [HttpGet("getMembers")]
    public ActionResult<IReadOnlyList<MemberDto>> GetMembers()
    {
        // Listeyi MemberService'ten alıp 200 OK ile arayüze döndürür.
        return Ok(members.GetMembers());
    }

    [HttpGet("getMemberById/{id:int}")]
    public ActionResult<MemberDto> GetById(int id)
    {
        return Ok(members.GetById(id));
    }

    [HttpPost("createMember")]
    public ActionResult<MemberDto> Create(MemberRequest request)
    {
        var member = members.Create(request);
        return CreatedAtAction(nameof(GetById), new { id = member.Id }, member);
    }

    [HttpPut("updateMember/{id:int}")]
    public ActionResult<MemberDto> Update(int id, MemberRequest request)
    {
        return Ok(members.Update(id, request));
    }

    [HttpDelete("deleteMember/{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        // Silme başarılıysa gövdesiz 204 No Content döner; üye yoksa servis 404 üretir.
        await members.DeleteMemberAsync(id);
        return NoContent();
    }

    [HttpGet("getMemberLessons/{id:int}")]
    public ActionResult<MemberLessonsDto> GetLessons(int id)
    {
        return Ok(lessons.GetLessons(id));
    }

    [HttpPut("updateMemberLessons/{id:int}")]
    public ActionResult<MemberLessonsDto> UpdateLessons(int id, MemberLessonsRequest request)
    {
        return Ok(lessons.UpdateLessons(id, request));
    }

    [HttpGet("getMemberSessions/{id:int}")]
    public ActionResult<IReadOnlyList<SessionDto>> GetSessions(int id) => Ok(registrations.GetMemberSessions(id));

    [HttpGet("getMemberMonthlyFee/{id:int}")]
    public ActionResult<MonthlyFeeDto> GetMonthlyFee(int id)
    {
        return Ok(fees.GetMonthlyFee(id));
    }

    [HttpPut("updateMemberMonthlyFee/{id:int}")]
    public ActionResult<MonthlyFeeDto> UpdateMonthlyFee(int id, MonthlyFeeRequest request)
    {
        return Ok(fees.UpdateMonthlyFee(id, request));
    }

    [HttpGet("getMemberDues/{id:int}")]
    public ActionResult<IReadOnlyList<MembershipDueDto>> GetDues(int id) => Ok(fees.GetDues(id));

    [HttpDelete("deleteMemberDue/{id:int}/{period}")]
    public IActionResult DeleteDue(int id, string period)
    {
        fees.DeleteDue(id, period);
        return NoContent();
    }

    [HttpGet("getMemberDue/{id:int}/{period}")]
    public ActionResult<MembershipDueDto> GetDue(int id, string period)
    {
        return Ok(fees.GetDue(id, period));
    }

    [HttpPut("updateMemberDue/{id:int}/{period}")]
    public ActionResult<MembershipDueDto> UpdateDue(int id, string period, MembershipDueRequest request)
    {
        return Ok(fees.UpdateDue(id, period, request));
    }
}
