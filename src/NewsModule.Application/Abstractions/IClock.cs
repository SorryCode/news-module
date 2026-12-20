namespace NewsModule.Application.Abstractions;

/// <summary>Джерело часу (спрощує тестування відкладеної публікації).</summary>
public interface IClock
{
    DateTime UtcNow { get; }

    /// <summary>Перетворює місцевий час застосунку (як його вводить редактор) на UTC.</summary>
    DateTime ToUtc(DateTime local);

    /// <summary>Перетворює UTC на місцевий час застосунку для відображення.</summary>
    DateTime ToLocal(DateTime utc);
}
