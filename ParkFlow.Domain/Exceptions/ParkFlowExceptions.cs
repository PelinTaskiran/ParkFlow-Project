namespace ParkFlow.Domain.Exceptions;

/// <summary>Uygulamanın bilinçli fırlattığı hataların tabanı. HTTP karşılıkları Presentation'da belirlenir.</summary>
public abstract class ParkFlowException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>Geçersiz girdi (400).</summary>
public class ValidationException(string message) : ParkFlowException(message);

/// <summary>Oturum yok veya giriş bilgisi hatalı (401).</summary>
public class UnauthenticatedException(string message) : ParkFlowException(message);

/// <summary>Oturum var ama yetki yok (403).</summary>
public class AccessDeniedException(string message) : ParkFlowException(message);

/// <summary>Kayıt bulunamadı (404).</summary>
public class NotFoundException(string message) : ParkFlowException(message);

/// <summary>İstek, sistemin güncel durumuyla çakışıyor (409).</summary>
public class ConflictException(string message, Exception? inner = null) : ParkFlowException(message, inner);

/// <summary>
/// Kayıt okunduktan sonra başka bir işlem Version'ı değiştirdi. DataAccess, EF Core'a özgü hatayı buna çevirir;
/// böylece Business EF Core'u tanımadan yeniden deneyebilir.
/// </summary>
public class ConcurrencyException(Exception? inner = null)
    : ConflictException("Kayıt başka bir işlem tarafından değiştirildi.", inner);
