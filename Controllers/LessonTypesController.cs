using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

// Ders türü listeleme, ekleme, güncelleme ve silme isteklerini LessonTypeService'e iletir.
[ApiController]
[Route("api/lesson-types")]
public class LessonTypesController(LessonTypeService service) : ControllerBase
{
    [HttpGet("getLessonTypes")]
    public ActionResult<IReadOnlyList<LookupDto>> GetLessonTypes()
    {
        return Ok(service.GetLessonTypes());
    }

    [HttpGet("getLessonTypeById/{id:int}")]
    public ActionResult<LookupDto> GetById(int id) => Ok(service.GetById(id));

    [HttpPost("createLessonType")]
    public ActionResult<LookupDto> Create(NameRequest request)
    {
        var lessonType = service.Create(request);
        return CreatedAtAction(nameof(GetById), new { id = lessonType.Id }, lessonType);
    }

    [HttpPut("updateLessonType/{id:int}")]
    public ActionResult<LookupDto> Update(int id, NameRequest request) => Ok(service.Update(id, request));

    [HttpDelete("deleteLessonType/{id:int}")]
    public IActionResult Delete(int id)
    {
        service.Delete(id);
        return NoContent();
    }
}
