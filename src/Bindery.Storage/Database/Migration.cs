namespace Bindery.Storage.Database;

/// <summary>
/// One step of the database schema. Applied migrations are never changed; schema changes always get a
/// new migration with the next version number.
/// </summary>
/// <param name="Version">Schema version after this migration (1, 2, 3, …).</param>
/// <param name="Name">Short description for logs and errors.</param>
/// <param name="Sql">SQL script executed in one transaction.</param>
internal sealed record Migration(int Version, string Name, string Sql);
