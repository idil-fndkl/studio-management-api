namespace StudioManagement.Services;

// İstek geçerli olduğu hâlde kayıtların mevcut durumu işleme izin vermediğinde fırlatılır.
// Örnek: oturumu olan bir salonu silmek. ApiExceptionFilter bunu 409 Conflict'e çevirir.
public class ConflictException(string message) : Exception(message);
