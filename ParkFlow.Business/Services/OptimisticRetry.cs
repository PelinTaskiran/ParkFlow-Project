using ParkFlow.Domain.Exceptions;

namespace ParkFlow.Business.Services;

internal static class OptimisticRetry
{
    /// <summary>
    /// İşlemi Version çakışmasında yalnızca BİR kez daha dener. <paramref name="operation"/> kendi verisini
    /// baştan okumalıdır; ikinci deneme de çakışırsa istemci 409 alır.
    /// </summary>
    public static async Task<T> ExecuteAsync<T>(Func<Task<T>> operation)
    {
        try
        {
            return await operation();
        }
        catch (ConcurrencyException)
        {
            try
            {
                return await operation();
            }
            catch (ConcurrencyException ex)
            {
                throw new ConflictException(
                    "Kayıt şu anda başka işlemlerce değiştiriliyor. Lütfen tekrar deneyin.", ex);
            }
        }
    }
}
