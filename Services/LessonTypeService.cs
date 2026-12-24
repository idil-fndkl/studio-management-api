using StudioManagement.DTOs;
using StudioManagement.Models;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

// Ders türlerini yönetir; programda veya üye seçimlerinde kullanılan ders türü silinmez.
public class LessonTypeService(IStudioRepository repository)
{
    public IReadOnlyList<LookupDto> GetLessonTypes()
    {
        return repository.GetLessonTypes()
            .Select(x => new LookupDto(x.Id, x.Name))
            .ToArray();
    }

    public LookupDto GetById(int id) => ToDto(GetRequiredLessonType(id));

    public LookupDto Create(NameRequest request) => ToDto(repository.AddLessonType(ValidateUniqueName(request.Name, null)));

    public LookupDto Update(int id, NameRequest request)
    {
        var lessonType = GetRequiredLessonType(id);
        var updated = lessonType with { Name = ValidateUniqueName(request.Name, id) };
        repository.UpdateLessonType(updated);
        return ToDto(updated);
    }

    public void Delete(int id)
    {
        var lessonType = GetRequiredLessonType(id);
        var sessionCount = repository.CountSessions(lessonTypeId: id);
        if (sessionCount > 0)
            throw new ConflictException($"'{lessonType.Name}' dersine ait {sessionCount} oturum var. " +
                "Önce bu oturumların ders türünü değiştirin veya oturumları silin.");
        var enrollmentCount = repository.CountLessonTypeEnrollments(id);
        if (enrollmentCount > 0)
            throw new ConflictException($"'{lessonType.Name}' dersini seçmiş {enrollmentCount} üye var. " +
                "Önce Ders Kayıtları ekranından bu seçimleri kaldırın.");
        repository.DeleteLessonType(id);
    }

    private LessonType GetRequiredLessonType(int id) =>
        repository.GetLessonTypes().FirstOrDefault(x => x.Id == id) ?? throw new KeyNotFoundException("Ders türü bulunamadı.");

    private string ValidateUniqueName(string? value, int? currentId)
    {
        var name = InputRules.Name(value, "Ders türü adı");
        if (repository.GetLessonTypes().Any(x => x.Id != currentId && string.Equals(x.Name, name, StringComparison.CurrentCultureIgnoreCase)))
            throw new ConflictException($"'{name}' adında bir ders türü zaten var.");
        return name;
    }

    private static LookupDto ToDto(LessonType lessonType) => new(lessonType.Id, lessonType.Name);
}
