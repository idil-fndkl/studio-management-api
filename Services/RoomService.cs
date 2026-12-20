using StudioManagement.DTOs;
using StudioManagement.Models;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

// Salonları listeler, ekler, günceller ve oturumu olan salonun silinmesini engeller.
public class RoomService(IStudioRepository repository)
{
    public IReadOnlyList<LookupDto> GetRooms()
    {
        return repository.GetRooms()
            .Select(x => new LookupDto(x.Id, x.Name))
            .ToArray();
    }

    public LookupDto GetById(int id) => ToDto(GetRequiredRoom(id));

    public LookupDto Create(NameRequest request)
    {
        var name = ValidateUniqueName(request.Name, null);
        return ToDto(repository.AddRoom(name));
    }

    public LookupDto Update(int id, NameRequest request)
    {
        var room = GetRequiredRoom(id);
        var updated = room with { Name = ValidateUniqueName(request.Name, id) };
        repository.UpdateRoom(updated);
        return ToDto(updated);
    }

    public void Delete(int id)
    {
        var room = GetRequiredRoom(id);
        // İş kuralı: salonda planlanmış oturum varsa salon silinmez, 409 Conflict döner.
        var sessionCount = repository.CountSessions(roomId: id);
        if (sessionCount > 0)
            throw new ConflictException($"'{room.Name}' salonuna bağlı {sessionCount} oturum var. " +
                "Silmeden önce bu oturumları Ders Programı'ndan başka bir salona taşıyın veya silin.");
        repository.DeleteRoom(id);
    }

    private Room GetRequiredRoom(int id) =>
        repository.GetRooms().FirstOrDefault(x => x.Id == id) ?? throw new KeyNotFoundException("Salon bulunamadı.");

    private string ValidateUniqueName(string? value, int? currentId)
    {
        var name = InputRules.Name(value, "Salon adı");
        if (repository.GetRooms().Any(x => x.Id != currentId && string.Equals(x.Name, name, StringComparison.CurrentCultureIgnoreCase)))
            throw new ConflictException($"'{name}' adında bir salon zaten var.");
        return name;
    }

    private static LookupDto ToDto(Room room) => new(room.Id, room.Name);
}
