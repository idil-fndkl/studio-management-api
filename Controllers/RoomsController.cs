using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

// Salon listeleme, ekleme, güncelleme ve silme isteklerini RoomService'e iletir.
[ApiController]
[Route("api/rooms")]
public class RoomsController(RoomService service) : ControllerBase
{
    [HttpGet("getRooms")]
    public ActionResult<IReadOnlyList<LookupDto>> GetRooms()
    {
        return Ok(service.GetRooms());
    }

    [HttpGet("getRoomById/{id:int}")]
    public ActionResult<LookupDto> GetById(int id) => Ok(service.GetById(id));

    [HttpPost("createRoom")]
    public ActionResult<LookupDto> Create(NameRequest request)
    {
        var room = service.Create(request);
        return CreatedAtAction(nameof(GetById), new { id = room.Id }, room);
    }

    [HttpPut("updateRoom/{id:int}")]
    public ActionResult<LookupDto> Update(int id, NameRequest request) => Ok(service.Update(id, request));

    // Salonda oturum varsa servis ConflictException fırlatır; filtre bunu 409 Conflict yapar.
    [HttpDelete("deleteRoom/{id:int}")]
    public IActionResult Delete(int id)
    {
        service.Delete(id);
        return NoContent();
    }
}
