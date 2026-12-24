using StudioManagement.DTOs;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

// Eğitmen listesini, eğitmen bilgilerini ve saatlik ücreti yönetir.
public class TrainerService(IStudioRepository repository)
{
    public IReadOnlyList<LookupDto> GetTrainers()
    {
        return repository.GetTrainers()
            .Select(x => new LookupDto(x.Id, x.Name))
            .ToArray();
    }

    public TrainerDto GetById(int id)
    {
        var trainer = GetRequiredTrainer(id);
        return new TrainerDto(trainer.Id, trainer.Name, trainer.HourlyFee);
    }

    public TrainerDto Create(TrainerCreateRequest request)
    {
        var name = InputRules.Name(request.Name, "Eğitmen adı");
        var fee = InputRules.Money(request.HourlyFee, "Saatlik ücret");
        var trainer = repository.AddTrainer(name, fee);
        return new TrainerDto(trainer.Id, trainer.Name, trainer.HourlyFee);
    }

    // Ad güncellenir; saatlik ücret ayrı UpdateTrainerFee işlemiyle değişir.
    public TrainerDto Update(int id, NameRequest request)
    {
        var trainer = GetRequiredTrainer(id);
        repository.UpdateTrainer(trainer with { Name = InputRules.Name(request.Name, "Eğitmen adı") });
        return GetById(id);
    }

    public void Delete(int id)
    {
        var trainer = GetRequiredTrainer(id);
        var sessionCount = repository.CountSessions(trainerId: id);
        if (sessionCount > 0)
            throw new ConflictException($"{trainer.Name} adlı eğitmenin {sessionCount} oturumu var. " +
                "Silmeden önce bu oturumları Ders Programı'ndan başka bir eğitmene verin veya silin.");
        repository.DeleteTrainer(id);
    }

    public TrainerFeeDto GetTrainerFee(int id)
    {
        var trainer = GetRequiredTrainer(id);
        return new TrainerFeeDto(trainer.Id, trainer.HourlyFee, "TRY");
    }

    public TrainerFeeDto UpdateTrainerFee(int id, TrainerFeeRequest request)
    {
        var trainer = GetRequiredTrainer(id);
        var amount = InputRules.Money(request.HourlyFee, "Saatlik ücret");
        repository.UpdateTrainer(trainer with { HourlyFee = amount });
        return GetTrainerFee(id);
    }

    private Models.Trainer GetRequiredTrainer(int id) =>
        repository.GetTrainer(id) ?? throw new KeyNotFoundException("Eğitmen bulunamadı.");
}
