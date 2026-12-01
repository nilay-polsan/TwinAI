namespace Twin.Domain;

/// <summary>Where the figures of a scenario come from (docs/domain.md, BR-7). Sample data is never presented as real.</summary>
public enum DataSource
{
    Synthetic = 0,
    Real = 1,
}
