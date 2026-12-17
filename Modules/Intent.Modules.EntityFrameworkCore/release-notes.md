### Version 5.3.3

- Improvement: Updated NuGet package versions:
  - `Microsoft.EntityFrameworkCore` 11.0.0 → 11.0.1 (net11.0); 10.0.15 → 10.0.16 (net10.0)
  - `Microsoft.EntityFrameworkCore.Cosmos` 11.0.0 → 11.0.1 (net11.0); 10.0.15 → 10.0.16 (net10.0)
  - `Microsoft.EntityFrameworkCore.Design` 11.0.0 → 11.0.1 (net11.0); 10.0.15 → 10.0.16 (net10.0)
  - `Microsoft.EntityFrameworkCore.InMemory` 11.0.0 → 11.0.1 (net11.0); 10.0.15 → 10.0.16 (net10.0)
  - `Microsoft.EntityFrameworkCore.Proxies` 11.0.0 → 11.0.1 (net11.0); 10.0.15 → 10.0.16 (net10.0)
  - `Microsoft.EntityFrameworkCore.Sqlite` 11.0.0 → 11.0.1 (net11.0); 10.0.15 → 10.0.16 (net10.0)
  - `Microsoft.EntityFrameworkCore.SqlServer` 11.0.0 → 11.0.1 (net11.0); 10.0.15 → 10.0.16 (net10.0)
  - `Microsoft.EntityFrameworkCore.SqlServer.NetTopologySuite` 11.0.0 → 11.0.1 (net11.0); 10.0.15 → 10.0.16 (net10.0)
  - `Microsoft.EntityFrameworkCore.Tools` 11.0.0 → 11.0.1 (net11.0); 10.0.15 → 10.0.16 (net10.0)
  - `Npgsql.EntityFrameworkCore.PostgreSQL` 11.0.0-rc.3 → 11.0.0 (net11.0); 10.0.3 → 10.0.4 (net10.0)
  - `Npgsql.EntityFrameworkCore.PostgreSQL.NetTopologySuite` 11.0.0-rc.3 → 11.0.0 (net11.0); 10.0.3 → 10.0.4 (net10.0)

### Version 5.3.2

- Fixed: With `Intent.Application.Mediator` 1.1.2 or later, the external-transaction guard in `UnitOfWorkBehaviour` emitted a `next()` call that did not compile, because the behaviour's parameter is now named `message`. The guard now takes the parameter name from the behaviour's `Handle` method.

### Version 5.3.1

- Improvement: The loading rule added to the handler and service skills is condensed into a shared "Persistence (EF Core)" section and still follows the lazy-loading setting.

### Version 5.3.0

- Improvement: Updated NuGet package versions:
  - `Microsoft.EntityFrameworkCore` 10.0.9 → 10.0.15 (net10.0); 9.0.17 → 9.0.23 (net9.0); 8.0.28 → 8.0.34 (net8.0)
  - `Microsoft.EntityFrameworkCore.Cosmos` 10.0.9 → 10.0.15 (net10.0); 9.0.17 → 9.0.23 (net9.0); 8.0.28 → 8.0.34 (net8.0)
  - `Microsoft.EntityFrameworkCore.Design` 10.0.9 → 10.0.15 (net10.0); 9.0.17 → 9.0.23 (net9.0); 8.0.28 → 8.0.34 (net8.0)
  - `Microsoft.EntityFrameworkCore.InMemory` 10.0.9 → 10.0.15 (net10.0); 9.0.17 → 9.0.23 (net9.0); 8.0.28 → 8.0.34 (net8.0)
  - `Microsoft.EntityFrameworkCore.Proxies` 10.0.9 → 10.0.15 (net10.0); 9.0.17 → 9.0.23 (net9.0); 8.0.28 → 8.0.34 (net8.0)
  - `Microsoft.EntityFrameworkCore.Sqlite` 10.0.9 → 10.0.15 (net10.0); 9.0.17 → 9.0.23 (net9.0); 8.0.28 → 8.0.34 (net8.0)
  - `Microsoft.EntityFrameworkCore.SqlServer` 10.0.9 → 10.0.15 (net10.0); 9.0.17 → 9.0.23 (net9.0); 8.0.28 → 8.0.34 (net8.0)
  - `Microsoft.EntityFrameworkCore.SqlServer.NetTopologySuite` 10.0.9 → 10.0.15 (net10.0); 9.0.17 → 9.0.23 (net9.0); 8.0.28 → 8.0.34 (net8.0)
  - `Microsoft.EntityFrameworkCore.Tools` 10.0.9 → 10.0.15 (net10.0); 9.0.17 → 9.0.23 (net9.0); 8.0.28 → 8.0.34 (net8.0)
  - `Npgsql.EntityFrameworkCore.PostgreSQL` 10.0.2 → 10.0.3
  - `Npgsql.EntityFrameworkCore.PostgreSQL.NetTopologySuite` 10.0.2 → 10.0.3
  - `Oracle.EntityFrameworkCore` 10.23.26200 → 10.23.26400 (net10.0); 9.23.80 → 9.23.26400 (net9.0); 8.23.80 → 8.23.26400 (net8.0)
- Improvement: Added .NET 11 NuGet package versions.
- Improvement: On .NET 11, PostgreSQL uses the `Npgsql.EntityFrameworkCore.PostgreSQL` 11.0.0-rc.3 pre-release until Npgsql 11 is released.
- Improvement: The Software Factory now reports a clear error when the MySQL database provider is used on .NET 11, because `Pomelo.EntityFrameworkCore.MySql` does not support Entity Framework Core 11 yet.

### Version 5.2.1

- Improvement: The existing-transaction guard (`HasDbTransaction()`) is now also injected into the `Intent.Application.Mediator` `UnitOfWorkBehaviour`, so a handler running inside an externally-managed EF transaction no longer opens a `TransactionScope`.

### Version 5.2.0

- New Feature: `UnitOfWorkMiddleware.Before` (Wolverine dispatch) now detects an externally-managed EF transaction via `HasDbTransaction()` and skips its own `TransactionScope`, bringing Wolverine to parity with the existing MediatR `UnitOfWorkBehaviour` guard (added in 5.0.46) and preventing MSDTC escalation.
- Fixed: In applications where every domain package specifies a custom Connection String Name (so no DbContext is named `ApplicationDbContext`), the MediatR `UnitOfWorkBehaviour` could be generated with a `_dataSource.HasDbTransaction()` guard referencing a field that was never created, causing a compile error. The guard is now only injected when the Entity Framework unit-of-work field is actually present on the generated behaviour.
- Fixed: The one-to-one `HasForeignKey<T>(...)` generic type argument in generated entity type configurations used the raw domain class name instead of resolving the type through the template's type resolution. Where the entity's generated type needed qualifying (e.g. a nested folder namespace such as `Domain.Entities.Customer.Customer`, or a name that clashes with another type in scope), the configuration would not compile. The type argument is now resolved the same way as every other entity type reference in the configuration.
- Improvement: Added default Template Classification and Priorities.

### Version 5.1.1

- Improvement: `ntext, text, and image data` deprecated warning will now only be shown for `SQL Server` database provider, as these types are not deprecated in other database providers.

### Version 5.1.0

- New Feature: Added a `Default Connection String Name` module setting that lets you override the connection string name used to identify the primary/`ApplicationDbContext`, instead of it always being the literal `DefaultConnection`.

### Version 5.0.48

- Improvement: Upgraded to properly leverage the newer `EmitOrPublish` API so as to be able support advanced Codebase Structure scenarios.

### Version 5.0.47

- Improvement: Switched AI skill guidance discovery from hardcoded template ids to role-based lookup (`TemplateRoles.AI.Context.Skills.Handler`), so EF-related guidance (data loading, unit of work, repository usage) is generated onto any CQRS transport's command/query handler skill file, not just the ones this module knew about directly.
- Improvement: Updated NuGet package versions.

### Version 5.0.46

- Improvement: When the MediatR UnitOfWorkBehaviour is installed, EF now automatically teaches it to detect an externally-managed EF transaction and skip TransactionScope, preventing MSDTC escalation.

### Version 5.0.45

- Fixed: Primary key `builder.Property(x => x.<Name>)` did not pascal-case the attribute name, causing casing-sensitive code regeneration mismatches when the domain attribute name was not already in PascalCase.
- Improvement: Added additional skill guidance around `Include`

### Version 5.0.44

- Improvement: Index modeling now supports unmapped columns.

### Version 5.0.43

- Improvement: AI Skill enhancements.
- Fixed: Naming conventions when adding parameterless constructors to Domain DataContracts.
- Fixed: Inconsistent casing in generated code.

### Version 5.0.42

- Fixed: NullReferenceException when LazyLoadingWithProxies is enabled but no Entity template could be found.
- Fixed: If you model a composite entity that inherits from a non-abstract entity it should report that it is not supported.

### Version 5.0.41

- Improvement: When Domain Constraints are installed, using `Text Limits` can also be used to specify string column lengths if `Text Constraints` are not being used.

### Version 5.0.40

- Fixed: Entity Validation had bug which would cause an infinite loop in some cases. This has been alleviated.
- Fixed: Implicit composite detection wrongfully used in logic to check whether Table / View stereotype was applied together.

### Version 5.0.39

- Improvement: `Suppress Connection String` setting introduced to opt-out of adding connection string settings to appsettings.json files.

### Version 5.0.38

- Fixed: `builder.Ignore(...)` was not being generated for owned entities.
- Fixed: Certain types of model changes would not be picked up until the Software Factory was completely closed and restarted, e.g. EF Core Type Configuration files might not re-generate correctly after saved model changes.

### Version 5.0.37

- Fixed: Text and decimal constraints on PK now correctly output in the configuration

### Version 5.0.36

- Improvement: Updated NuGet package versions.

### Version 5.0.35

- Improvement: Updated NuGet package versions.
- Improvement: Improved installation process when multiple persistence technologies are present.

### Version 5.0.34

- Improvement: Updated NuGet package versions.

### Version 5.0.33

- Improvement: Updated module documentation to use centralized documentation site.
- Fixed: String escaping quotes better supported for default values in Entity Type Configuration classes.

### Version 5.0.32

- Improvement: Added support for singular DBSet names
- Improvement: Updated NuGet package versions.
- Improvement: Doc on self-referencing.

### Version 5.0.31

- Improvement: Updated NuGet package versions.

### Version 5.0.30

- Improvement: `Default Value Constraint` can now be applied to primary key attributes.
- Fixed: Missing required NuGet references now correctly added.
- Fixed: Enum check validation now correctly handles nullable enum attribute.
- Fixed: Increased `order` value for some `OnBuild(...)` method invocations to ensure they happen sufficiently after `OnBuild(...)` from other modules have been invoked.

### Version 5.0.29

- Improvement: Updated NuGet package versions.
- Improvement: Configure how Primary key values are being generated by specifying the `Primary key value provider` application setting in `Database settings`.

### Version 5.0.28

- Improvement: Modernized `MIGRATION_README.txt` file to rather be a `readme.md` in the `Migrations` folder.
- Fixed: Incorrect 'HasForeignKey' in specific scenarios.
- Fixed: Fixed spelling "SQLite" in places where it was written "SQL Lite".

### Version 5.0.27

- Improvement: Enhanced composite model handling so that you no longer need to explicitly add the `Table` stereotype.
- Fixed: Duplicate owned entity configuration methods would be generated by the `EntityTypeConfiguration` template for certain modelled relationships.
- Fixed: One-to-Many relationships with Value Objects in SqlLite not generating migrations that auto-incremented the primary key.

### Version 5.0.26

- Improvement: Updated NuGet package versions.
- Improvement: SQLite support.
- Improvement: Added support for column collation.

- Fixed: This module was introducing an artificial dependency between PagedList in Application and the IDBContextInterface which should be movable.

### Version 5.0.25

- Improvement: Added Validation when modeling composite entities with multiple owners.
- Improvement: Added functionality to optionally not publish entity configuration creation event.

### Version 5.0.24

- Improvement: Updated NuGet package versions.

### Version 5.0.23

- Improvement: Updated NuGet package versions.
- Improvement: Added documentation and topics related to modeling many-to-many relationships.
- Improvement: Added stereotype descriptions in preparation for Intent Architect 4.5.
- Fixed: OnInstall of the module will now configure the Domain package to avoid SF execution errors under certain conditions.

### Version 5.0.22

- Improvement: Added documentation for modeling Entities as one-to-one relationships.

### Version 5.0.21

- Improvement: `Primary Key` stereotype uses `Data Source` to determine whether a `PK` column should have the `Identity` specification or not.

### Version 5.0.20

- Improvement: Updated NuGet package versions.

### Version 5.0.19

- Improvement: "MIGRATION_README.txt" now aware of `DesignTimeDbContextFactory` and removes `Package Manager Console` commands when it is being used.

### Version 5.0.18

- Improvement: Added support for `Domain` and `Services` naming conventions for `Entities`, `Attributes` and `Operations`.
- Fixed: Added protected parameterless constructors to Data Contract records to resolve EF Core proxy instantiation errors when executing stored procedures that returns Data Contracts.

### Version 5.0.17

- Fixed: `HasNoKey` will no longer incorrectly be added for owned entities with no primary key

### Version 5.0.16

- Improvement: Included module help topic.

### Version 5.0.15

- Improvement: Updated NuGet package versions.

### Version 5.0.14

- Improvement: `PagedList.GetPageCount` method, as well as various methods on the entity `Configuration` made static

### Version 5.0.13

- Improvement: Udpated the `DbMigrationsReadMe` template so it respects `CanRun`.
- Improvement: Small cleanup with regards to coding style

### Version 5.0.12

- Improvement: Generated check constraints in type configurations for enums now use inline expressions to make the generated code neater.

### Version 5.0.11

- Fixed: SQL Check Constraints on Enums will now have distinct variable names for multiple domain Class attributes that are Enums.

### Version 5.0.10

- New Feature: [NetTopologySuite](https://nettopologysuite.github.io/NetTopologySuite/) introduced to store geospatial coordinates in [PostgreSQL](https://www.npgsql.org/efcore/mapping/nts.html?tabs=with-datasource), [MySQL](https://www.nuget.org/packages/Pomelo.EntityFrameworkCore.MySql.NetTopologySuite) and [SQL Server](https://www.nuget.org/packages/Microsoft.EntityFrameworkCore.SqlServer.NetTopologySuite).
- Improvement: Updated module NuGet packages infrastructure.
- Fixed: `HasComment()` will support multi-line strings.

### Version 5.0.9

- Improvement: Updated NuGet packages to latest stables.
- Improvement: Added support for SQL Check Constraints on Enums when `Store enums as strings` is on.

### Version 5.0.8

- Fixed: Issue were modeling an Association end as both `IsCollection` and `IsNullable` caused problematic behaviour.

### Version 5.0.7

- Improved: Postgres enabled for having "Included" index columns.
- Improved: Added `Maintain Column Ordering` setting, which configures SQL column ordering to reflect the model order.

### Version 5.0.6

- Improved: Set your default schema name for your `ApplicationDbContext` and your HistoryTable.
- Fixed: Checking for types with serialization will also include Record types.
- Fixed: Index Filters were not escaping `"`s correctly.

### Version 5.0.5

- Improvement: Updated the `Database Settings` stereotype icon.

### Version 5.0.4

- New Feature: Introduce multiple Db Contexts by making use of the `Database Settings` stereotype on a Domain Package and giving a unique connection string name.

> ⚠️ **NOTE**
>
> The DbContext template signature has changed, if you are building your own modules while referencing this one you will need to update your code.

### Version 5.0.3

- Fixed: Enabled non-conventional ordinal types as primary keys.

### Version 5.0.2

- Fixed: Resolved several issues around TPC Inheritance hierarchies with ForeignKeys.
- Improvement: For EF 6 & 7 the `ErikEJ.EntityFrameworkCore.SqlServer.DateOnlyTimeOnly` nuget package will be installed to introduce `DateOnly` support for SQL Server.
- Improvement: Updated to .NET 8 for Module project.
- Fixed: `Pomelo.EntityFrameworkCore.MySql` will now install its appropriate version compatible for EF 8.

### Version 5.0.1

- Improvement: Changed the way the DBMigations File works out the start up project.
- Fixed: Resolved several issues where DbContext file would not generate correctly based on `Entity` names.

### Version 5.0.0

> ⚠️ **BREAKING CHANGES**
>
> This version removes generation of "implicit" primary and foreign keys (for cases where they weren't explicitly modelled in the Domain designer) which means that in rare cases minor changes will need to be manually applied in the Domain designer if you wish to avoid requiring any changes to your actual database schema.
>
> Before accepting changes by the Software Factory, carefully review any proposed changes to generated Entity Framework type configuration classes and use them to show you which changes may need to be applied in the Domain designer.
>
> A quick way to have the Domain designer apply "default" primary and foreign keys to a Class is to right-click it and select the "Auto Manage Keys" option.
>
> Should you have any questions or require any assistance, please do not hesitate to [reach out to Intent Architect support](https://github.com/IntentArchitect/Support).

- Improvement: Removed support for implicit keys, allowing keyless entities to now be modelled.

### Version 4.6.2

- Fixed: Using CosmosDB on a one-to-one relationship will no longer generate an implicit PK field on the composite entity.

### Version 4.6.1

- Improvement: Added support for Oracle databases.

### Version 4.6.0

- Improvement: Moved `PagedList<T>` type into this module from the `Intent.EntityFrameworkCore.Repositories 4.5.0` module since pagination is an separate concert to the repository pattern.
- Improvement: For Postgres, added ValueConverter for `DateTimeOffset` to ensure these are persisted as UTC.

### Version 4.4.16

- Improvement: Updated to be compatible with .NET 8.
- Improvement: Added a setting for making `Enum`s persist as strings. (with thanks to [@shainegordon](https://github.com/shainegordon) for their [PR](https://github.com/IntentArchitect/Intent.Modules.NET/pull/12) for this).

### Version 4.4.15

- Improvement: It is now possible to [enable split queries globally](https://learn.microsoft.com/ef/core/querying/single-split-queries#enabling-split-queries-globally) by selecting the _Enable split queries globally_ application setting (with thanks to [@shainegordon](https://github.com/shainegordon) for their [PR](https://github.com/IntentArchitect/Intent.Modules.NET/pull/9) for this).
- Fixed: Index Columns being generated in the Entity Type Configurations will now refer to the actual Attribute Name as opposed to the Column name.
- Fixed: Adding base class attributes to Indexes was resulting in broken mapping code, this is now resolved.

### Version 4.4.14

- Improvement: Enabled option to enable generation of `IApplicationDbContext` for use in an application's "Application" layer. See the [README](https://github.com/IntentArchitect/Intent.Modules.NET/blob/development/Modules/Intent.Modules.EntityFrameworkCore/README.md#database-settings---generate-dbcontext-interface) for more information.

### Version 4.4.13

- Improvement: Added `Join Table` stereotype support to the module, for specifying _-_ joining tables name explicitly.

### Version 4.4.12

- Fixed: Protected constructors required by EF would be generated for entities to be used with alternative persistence technologies.
- Improvement: The MIGRATION_README file can now be configurable and mutable by subscribing to the `DbMigrationsReadMeCreatedEvent` event.
- Improvement: `Cosmos DB Container Settings` stereotype can be added to Folders and Entities in order to manage the finely grained Container and Partition Key management.

### Version 4.4.11

- Improvement: Made EF Core lazy loading proxies a configurable option, which is `true` be default for backwards compatibility.
- Improvement: Moving the on-load script from a class level to a package level can drastically improve loading times.
- Fixed: When a Source-end association name is not in sync with the class name, Entity Type Configurations on a Cosmos DB setup will setup the wrong foreign key.
- Fixed: Column names will escape quote characters.

### Version 4.4.10

- Fixed: Composite Entities will now also have Index columns rendered.

### Version 4.4.9

- New Feature: Setting for decimal default Precision and Scale.
- Fixed: Parameterless `protected` constructors were not being generated as required for EF for owned entities.

### Version 4.4.8

- Improvement: Nullability warning on EF protected constructor improved to include association properties.
- Fixed: Incorrect EF type configurations would be generated for `0..1 --> 1` and `0..1 --> 0..1` (aggregational) associations.
- Fixed: In some cases the `DomainEntities` property wasn't getting `Ignore()`. Fixed a check to ensure it gets applied correctly.
- Fixed: There are some inheritance configurations which would have wrongfully added Keys and such on leaf-dependencies causing EF startup validation errors.
- Fixed: In some cases an `Id` was added to Entities when it should not have been. Fixed a check to ensure it gets applied correctly.

### Version 4.4.6

- New Feature: EF Patterns implement support for Schema stereotype.
- New Feature: EF Patterns implement support for Sort Direction on `Index`s.
- Improvement: All EF Core NuGet packages are now updated to use the latest versions to date.
- Fixed: Mapping issue 1-1 relationships with varying PK names didn't configure as the child PK being a FK to the parent.

### Version 4.4.5

- Updated tags and project URL to point to GitHub repository.
- Improvement: SQL Table naming convention is now configurable in Application Settings.

### Version 4.4.4

- Improvement: Updated `Intent.EntityFrameworkCore.Interop.DomainEvents` interop version to `4.0.4`.
- Fixed: `EntityTypeConfiguration` would create invalid `ToTable` statements in under certain conditions.

### Version 4.4.2

- Improvement: removed some compiler warnings.
- Fixed: Duplicate DbSet names that were supposed to be de-duplicated will regenerate their Type names to ensure to be unique.

### Version 4.4.1

- Fixed: When an index had an `Included` column, `.IncludeProperties(...)` was always generated which would result in uncompilable code for database providers besides `SQL Server`. Instead of generating uncompilable code, the Software Factory will now show a warning.
- New Feature: `Entity` `Property` comments are set on database fields.
- Fixed: When using `Cosmos DB` as the database provider, the `DbContext` template was not generating a required `using System.Threading;` declaration.

### Version 4.4.0

- Improvement: Value Objects can now be serialized to a JSON column.
- Fixed: One-to-one relationships with the `Table` stereotype didn't provide the correct foreign key relationship.

### Version 4.3.2

- Improvement: One can now have this relationship for relational databases. ![](data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAZUAAAEQCAYAAAB4JulQAAAAAXNSR0IArs4c6QAAAARnQU1BAACxjwv8YQUAAAAJcEhZcwAAEnQAABJ0Ad5mH3gAAG7BSURBVHhe7V0HYBRVE/5SLu1S6SWRjmIDC3bsCKLYsHfsvWNFxd57F7FhB8X+22g27I0iKAIKAUKH1Mul/PPN3iV3e3sJ5HLkkrxvM9m9mTf79t7N23ltZ+Nyu/Wuhg3VwolPSIQrPh4ebzni4nwCH6olgTstHcUlRSILFsaqbmVlFXK7dseS/EVISIj3cS3E6jWbsqpFrOqasqpFfbqmrGpRn25zLau0VDfi+vYbIEltEE6cKCbGJ8BbUS4fQrSRnJwKj6fUQRabulVVVWjfrhNWrlqOeEkXhBb4fU1ZBcCUlU/ggymrWpiy8gl8iFA3KSkFpqciiNVrNmVVi1jVNWVVi/p0TVnVoj7d5txTiY+LixehneJs5JCGmxM/ZnWFJ188rCyI7HKhJrlmoSbRFZ4pKx8F6jmlEZ4pKx8F6jmlEZ4pKx8F6jmlEV4zLatgF2hgYGBgYBABjFMxMDAwMGg0NJpT4XgayfeBczo1vBDi5sCPqq5uIuNmkyk0TRTyJTVLXWeZgsdh5EqbmK/BxiGwzJQ2sZyDqCl0dRMZN5tMoWmikC+pWeo6yxQ8DiNXcsh3cyEut1sfx9zi4xOQmJAAj9ej42SB4AW609woLilGeXk5PB4PEl0u/aJEfHxigG4wLF3niSAiWrqVVZXI69IDi5cuRIJ8Nzti8Zrr1/X/RuUNzNc34ebj+cGVJ/5JwpCVJ4K6dDct3zg1/sqKSqSmpiAxMVF0Lbuq+/uyrILlVr6bX7dK7Kprl+7IX8qycrKryPMtLStFaWmppvGnq7+c/fk25DeibqLvmoMRiW7LrIOR6m6GOihUVVmp50lJYT1zBVxzsLal2/B6lJaahrjuvbcOdSrCiRdFl5yAF+1w1UhJdmPRfwtx9JGHY8iQA6UAuqjRELwYblXVVfo5CHLuBLl5VFZUhJ5XEC1dfuHUFLdUUOfCisVrbkxdphNWDVgEnFarlHIJAX9fMY6y0hIroQ116kouvKlUVEq+zNiGQF0es/Lk5y/D2OdfxKyZc9C5U1eUeYpD85Ws6rNJ/++7OXWrKqvkmnOxbPkSSWer/I2Qr9cjN434OFx+2YXYass+SHIliUiE8lenbXATPV5faL4boxuvN6LG1K23DqpuJNfc9Lr8LCo+1F8XmL5KyiUEwquvDobVteUbL4mLiosw47sfMe6Fl+XenYrU5OSo1KOUZHEqPXqFOhUabYJ4Qi5lY0/EbgC8EXg8Xrz+6vPwVlTjw/99jv/+WyLpQ1sfjmCO9gvaWESgS6N2MuaNQhNdc4suK0nH1lNeXheMPO0ETJ48Gfc/8JhUYlaE4Bt0fTaprSRpYZU4tLCiqcuGVOeOeVhWsDik9R1pvp4yL3bfbWc88fhDeHbca/h7/j+S1uqx+BIZu9pYtOKy4v06JycLu+8yEAcdtDcOGnKY2KNXzl+1yTZZnz2nsqfSkOGvEumKn3PWSOy408546pmXkJycpGkNDDYVND62AisqKnHDtZdi3LiX8Mlnn2o33Y76ut4tafirUlr62VnZGP/yOK1ji/5bLK3AZMfrMzCoD9oREEcwoP92GH7wfjj9jHNR7vWKfdoabxHWIx3+yuveN8SpUBj8kEutMi+OJ/vwg4m48urbxDMlh1yYgcGmgi2fPn164YD99sApp56J7Owsn8RCXTZJaGVIlcpQ6tDCiqIub/65XbphydJ/pQVn66lEkC/nUI464jDsOWhvvPjSG8jISPdJDAwaBtrbunXrcd9dN+GKq67BgoUL4eJceAAiqQuUp6Wkbfrqr6qqamRlZ0r3qExbacahGDQGeENes3ot2rVtqw2X1o4KcVZbbtkHixYt1pEAA4NIQSdAW1pWsAJ5eV31qf1ooAEeQTo2cnF0LnZPZWAQORxHY1sfWAxSv9gTavCgvIFBCOJQ4a2kaQmiU9ca3M0wZm5gEGVUq2exjg0MGgtR7gzEcwVAKFXbyEHmO4GBQWMj2N5sdldDDmm4OfGjqis8veYwsiCyy4XqytcqDgODRkeDbTKIHNLIFp+Wlg478cEZzuKnprp1JYBd5uZkjBn6MogK4pHuzgiyOb/dhbNJv5whuzWdjaKq6063HtqUfYiM+4bmK+fjMynRGqIwaMUQh5CcJHYXxmYjrUcJqe70MV5vOQKpXIgThVWVFSj1lKGiolamT88nJeLQQ4Zh6vRvkJTUeicRS8vKsH79Bn12wE+cZOaKik2Zb6KO11sRsnqoNYEtHy4jHrjz9hj3wotyo06osbn6bNIv56IRPkVcUeENkUVLl/UhPT0Tq1evQGVl4+VbVFSMvfbaHZ7yKuQvXdZqbKOwsAiFRUVIkN8/QcqG5VBSUiL3GddGLwriPBQnofk8RV1gunXrNuixy5Wo+5YO3md23mkAZs78DfP++lt7F4F2F0ldUF257zUg9L2P57vI1go6lOGHHIRvpn2Ib6bX0pWXnSeFXak3yQp9/sJ6BsMPOhA/33ImXt0P3HkAyso8vlStG8H2ZrO7GnJIw82JH1Vd4ek1h5EFkV0uVFe+VnG0GtCh3HbLtVqnttl6S5SWenDnbdfhk4/eREZ6Orw19alC6xdB5+HnVUo9opPn8ust+/bS5zIC65tfhzyPpxwZmRn4aur7OPaYwySvMpW1FjTYJoPIIY1sZj1wBOCzFQxHMfqmu3DSaefjhZdew9Ah+6Fzpw7YsKEQ7du1RYf27dC2TbY+d0DDZouzY4f2yufnrKws3HLT1Tj3zJO1tUSDNzBorSguLkGFtHhPPeloJEvvpKiwWOsSnwDnQ3esO6xX7GWw/vE5uQ6++kR5586d8NiDd0iDb7D2dDg0SRnTsJXNRhzrYKeO7ZEpzqewcL1pzDUyjFOJEIz7M++v+fjl15koKFglXcdEpKalYu9Bu+PFcY/hhecexcsvPIGt+22pleD2MVfj+bGPKP+aqy7CkUcMww79t0HX3C64+PwzW12LycAgEPFSn5YtL0C/rfpir7121REBNrSkEYzR11+udYf16tSTj5FGWBLuvfNGvOCrT/fdfZPUoTOQKT2Q/ffbG2eMPBE3j75KZUxz7Ijh2pIeff1leo5nnrgP8XEJNT0Yg8aBcSoRgLbokVbOhDfG4c8/vsZVV5yPl8a/idWr1mDUFRfg88nTse/gIzH9y29xxWXn4bKLz8G2226DE04+Bxdeeg323WdPFCxfgT9mzcXsWX/ixlvvRZo4JAOD1goOq5R7KzD+1Yk47eRjkS69CTa0ONQ8cMcBePyJ5/Dhx5/h2GMOx447bCs9k4549bUJuPq6W3DqyIsx5o775STQUYNffv0DA6TB9szYlzDh7fdx3DGHYfihB2FnOc+VV9+MCy6+BinS0zFoXMTTS9tJwWPuuDnIDFgBoBOINNApU7/S7vavv83USSt2sf/++x/tui/6dzFSU5KRkpKK4qJizF+wCCsKVuokZJscKxwJxyOpz0rV2mG3uUC7c7LJGgrDj6auxdVEDjKyLTn/2+VKYfi1521tiANfgzDxnQ+0Z7/zjv11yCo5ORllnjIcNnwIevfsjvl/L8R//+Xj9DMuRcdOHXD1lRdi7NP3o/sWeWDEYNajlOQUHWIeNvQAbL9tP8ydNx8uRhyurMSq1WuwVHpEZR5P66xzNeYZanu6OfB9CqrK/05puMVrbP06yJWY5Mg3sEKLMBbOuvUbcO/9j6uR3nLzKCRI+SxY8C/OOP1E7ZKfcNwR+PnXmfjks8lwp7vx7JP3Sxf8CqSnpwtvqlaeHj23wNCD9tMJxFaN6nhdPedkc35ysknqJMRbe7sskBpbN1F4XC3DfaisljY5X5VxxVfrci2cV0xLTdWh5Pc++AQZGRlwp6Xht99naQPu7/kLpS79gV+k8UaHcfrpx2HVytWYPWce+m3VR+tiZXUVBu25Kzp0aKu/zT/SiPvpl9/lHHPwx6w/tSdz1eXn49YbR+kyWIbqb12o1ntUiM0JRVIXVDdBKKdN+zH004HETBl6nD9IZWWFenK/jN4oNSUFhxxyMKZOa71LilkO7rRUJEkl+FkMdkNhkRp2504dkSDldfOt96Jnjy2QLOXz+x+zcde9j2HlqjX4Y+Zs9OjRDSXFJbjjroewcNF/WpHooNasW4e//1koP1DrWN4YCJanLineqT9ef/1Naa2mbrRNqlzuvbRFtmpDZFHU5ZLMDHcWiorXa7pAWST5eqWhMWjQHtKSrkD+0uVqHy0dLMs2bXKwdt16rTP/LV4qvEqtN//7ZLI6km232UrnTPh5/j+LNKT71v36qv28/tYkfPf9L0h3cwg5HgulYff+R5+hd6/uaNeurdyvvsavv8/GrNnz0KNbHhYvzsf8+Qu0B1NQsLJVlLG1pLg/5s79U+49/4pzSAyyu0jqAnXpWDY59D27jvzhn33qCdx4y73S2nb7JK0PDB1dLj0LdtdZ0Gw5cSUJW1T8YYpLSlBdJT+EyPxzJfyx2BvhD8IuPZ/H4NJHb7kXLtFjePPWCNpVdlYWzj/3FBx08GFok5Pjk9SioWHkiWjpRiv0fVFREUbfcI00Vsrxw4+/qE21BpSVlYktVMHtTtMJetYnlhPrGOtXSN2Rz6xTBOsPG3Gcg+F7blzSemZa1lM5iTRaqJNYWwfjpcx9N9HWUr58lu7cs0/F2xMnYPLU6VqOgYi0HvHhyHgq2knBY+64OcgMxBjFK9OpsoXDsqGX5hp5/lD8nO5262dWEH/50YDJox57KOTRkZDXWh2KHXabI1kCSpzlSmH40dS1uJrIQUa2Jed/u1wpDL/2vK0L7K2yvhD+xhg/89ix7oijIM9ff8ijDp9roYxReTMkPeXaihZ5zXmkfvJcrcWhBEF6HLrz2VsQhbVJVVC75H+nNNzM6i8DAwMDg0aDcSoGBgYGBo2GTX7zI8c127Rtg2eeeAzX3XSXdCGtrqqBQSRgiI2crCxcdMFIDB12uM7bBaIumyR0LDi14W+si7U3PzJkyY03XI0160rw3fc/t84hGoNGR0lpGS4453RMencSJk+ZqsONgYikLlDONz/Gdcnr5TBRL8rxiY4TMqxEOTnZePmFcXjxlbfMPIBBo6BanAqXjw4dsi/2P3CoOJU2Pokf4W2SoEGnp7lR5DjBGD1dTtTndu2BJfkLJZ19or7h+XKi/vrrRqFtu06YOWtOq1wRaND4YGy0o48cjieefBJTp3GiPtSpRFKP3KniVAbuur/j6i8qWEvHKvmhBvzMJX1PPfkAZs+eZ4zdoFFAg6SBd+rUFsced4Y2XOwIZ5MKsWLaInvSITJBtHR53anSOistK3GohA3Pt7i4GOedewZ23XVncVhLW8VyV4Pog0uKd9phe9x55/348affkGR/VXWE9YjRpRvUU+HQxDNPPo6rr78d7nQz/GUQOfgUdE52Ni675CwcdPBwhyXF0ettRKIbzZ7KjaOvxarVRZjx3Y+6csnAIFJwufVFF5yBd999F5OnTIlOT6WhcyrPilNp7c+pGDQe2FjxP6cy5GAzp+KfU1nfyp5TMYguap5TefvtqM2pmNVfBgYGBgaNBuNUDAwMDAwaDQ12Kg4TMQYGjqCtVFZVo6y8GkWl1SjxABVVccaGDAwaCaxLVdVSx7ysY1UoLvPVsSaoZA0OfV9zbGBQB2glFRVVSJKjA7dNw1XH5OCkvSrQ1lWEcoZkspIFwW5zQXYXRq4Uhh9NXYuriRxkZFty/rfLlcLw/eczMKgPtJIqabRVSKNtz15JuOSIdrjg4Hh0SV0Hb4XYkZUsGD7bstudUlibVAU9H/87peG2EaHvnfnBUzQGBs6gsbsTEnDreR0x6qplOGDXz9C73RzcOGIVclPXiNHbLImh7x3sLZAc5S4rZDf3IbIAanRdIS6xdOIHUkPyTYjncn3HW4KBQQ3kXo4q6aFcfGRn3HTzegzffwrysn/AlYeuxaBuK1DiCb1bJyQkOtpcRHWBuglSH5hdKFXr3g+7vD5D58oVXcccAEYfJUUCRiy1v2+E77Q275iOXRSXVeOcwzOw7R6/AJ5F+HRKEi4YtyPGf1GMUUeuREpcqXTbA63Nsr1Qqtsm48QkGSNP9yHyKOoKsTo48SPLlxBBGNDmafuBqKio1Be/cd9QsN5yhRAjBPtBHuu0QWzCIz2UoTunYdhx84Giv/DP/Aqc8/gOuGeSCyftuwp57lWoqLLNdNDouLNTnTa5EfYsB/HeCq+0Fu1UofuKEL5FXFYcztxpfI8/fKc+vOZ3LHQmRx1xqFJDHQsr0UknHIWDh+xf41hYqa66/AIcftgQ41hiELSRiuJS7LGrWGlhASoKS7FNtyIc0X8+DhrUBrk9s9E2eX2wUxHLLHewufpskhReFl3dquoqR35k+Xo1fLtVXYNBW+cbEK8U2/c7FjoSvlr3jluu1X1DHAvra6dOHXD9tZfqi7LoWMhjXX78kTuNY4lBsI55xR523ykTKJ2PiqIytHWX4pidF+DwQXFo36Mr+rRfr/MrgagU+whne5HUBcoaPfQ9HU73bnnSheL7RSr1hTt8GxvDUbcR4yyVAuADOIFg6ACm4at316xdpy0lPxH+ltMzY8fj7Xc/Ek61pue527dvi5zsrKCWlUEsIR7V3jV865TsU9Gxaw+MubILdt+/P+LTO4p1We/CCITd5gLtzskmaygMP5q6FlcTOcjItuT8b5crheHXnjcUtHXafOfOHbS+sXeyfsMGlEljK7dLZ/CJaL7Lh/HU/OAwJJ0C69g6qTdrpZ5Rl/WIe1KhnGfRosW4+rpb5bhIHRbTl0r9Y51mGoNYhPQhKtYB5XKfrExGcnoerrmoEw47Yjsk5vSRm7x1Hw2C2hh3obanmwPfp6B2yf9OabjZ+kSNA7Zu+CKcjAw3PvngdTzxyF047NCDxIDX46AD98E5Z55c41joUPbcfRdMeG0sHrr/Vnz64ev6+t3TTz0eF5w3Ut8lzf2pJx+L2265BheeOxI79N9O04975kEx9lyUc8Y3bN/JoClR6XJh9lz5bRK3Q5x7G7ja7oDKrF2Q0GEv/D17AQpKssToW9dvxwlN1hHuGwpGIGCjjee54brLpS48gNtuugpxifHqZG6R45ysTHUsdCheceqsPxxFeOXlJ/Hx+68iMysLb0s96prbRemNl5/S+vn5x2/pQ3Fjbh6Fpx67Bw/cd4s0BstMDYtB8AZfneDCrL+K5WgHJKZvjcTsAajKHIj49ntg3epVmLU4HYnxm+/Xi4pT4dK2BGktXXv1JRj3wqu44upb9JWd7K189sV0PDvuFX2TG8Gey5kjT8DY51/FOedfhdWr12p8Gr63ncRZKO455MVu/3ppOQWmL5ZWFCdKDWILNOHy8krs3jcZWVmdUPBvFeJT+iCp/dZwpXdC4V8f4Ik3y+BNyJIWTuu5XdG26Uw4pMSGVyQ97Ao51/bb9dOG1RWjxuDJZ17SEYI0dypuvvV+rJVeCD+z/hy4/yB0y8vFyHMuw0svv6nOhq+ELSktVcdEYgRbpuUIwP777lmTfvyrE0zg2BiFtxLo0a4au+zYA/N+LUSVqyeS2/eTxltvFC/5ES++/BtWVPQQO9h8IznRuRtLpeFb1zq0b4vFS5aissKLP+f+jcSERCQnuWocCsHotAzP8fvvszS+0dJlBeIkrK4WXytK42dFtG5TVtc/MP2ymvS+7plBTIBD+llJ5bh05FZYseBbuLxL8NU7H+G1J17F03c+hHOvn4uF5f3hSqjapF+ODRbGxVq2fHnIRHWsg8NH3bbIw7bbboPXxr+g+1Tfa3MbApZFVmam9uaV1qxFWUmZDkO4pQFHh6Lp5Pxb5OUhX+oKV+388cdsvRamk1Ook2NdY10k6GC6SXrWxZr0fCe5Sg1iBdIBxYY163D9edujYP5s9Mr9D9MmfIW3x76Klx94BJdeNxWf/zNAGgSbVsciRXx1tRhTCNnWHttk8s+n7gy+O5rzIByf3W6bfuJE0rDbLjupsXrKvUFzKuxlLF+xEvtKy4jfvGePbtpdJzhf4k5Lw4D+22jFoPPguQs0/V6avk/vHlIZmLruazLYfNCfr7wU1569A+bM+A79+hZg4vupeHVGB4ydkod3ft8G6xP6INXldTT2YHurtbsqsR+X9IBHX38NvKXrccbIU3WopyYNtyAdPwXacpg0DdYVnl5zGFkAsXHUs1d3PPLQvdh+++00tD0bSKwXjrpWcTiC71dnXVi5ahW6du6MvK5d0KNbHjKyMrQqsAfvn1NhTLI5c+ehl9QtOpK9B+2uDTJO1rKBx45il04dkZ6Zrun5ut3Zkr53T1/6vfeQG1OKXJOKDWIA/C3KSj0Yff7OWDznN2zTcxZefasdpsxJxKOf9Mb4b3tjacW2SE0JXrHlR61d2u1OqMF1QUi2hE5dthjjciWJkdVSEkkMKzkpWQ3SJXu/LDHBhYzMDBw8dAimTv9G0wWCXfqhB+2HyVO+whdTvsTppx2HQXvuou+Znjl7LvLyOuOgA/fF9z/8IudLVKfCEPojjjwEB+w3CCmpyVi8OB+vv/kOzjjteOwycICkc+GvvxdoBeAQ2JsT38OxI4Zj6OD9UC75zf9nkfaEeD6DpgXvO4VFHlx4dE9g/RJs0eZ3XP9cR/y+Og8bvBlyc6oWGxLDsw150Ug5jj9w5wGYNOkDsbHMGpvz26RLbI1h5pcXFGDYwUMwY8YPmDv3L6S53SpPTk5Vewq0V79uOHv2yxuqS9vMSM+Et6Jc0tWtmyzfb7m0/nfbdSCmTfsKCxcuxGefT9MX3dnPyxbTPnvviZLScuQvXa76fnAuZcu+vfT9MxPf/kBHBU458Whs2aenDmd9MfUrjLr8fMyZMw8lZWXqfP6evxCp0ns58/QT0bVrZ6Snp+GZsS9Lw609jhg+BN26dYWnrBxz/pyHvn176xAZHdfZZ54svZyuOqfy4UefaV4GTQupKij1VGDwjjnYuks13PgFr3zmwqfze6CgJAdpKZDGlzQm4kMdioa+37E/Fi5YgKViV2zwB9pdY9SjuNxuvUPaH7zo4GiUPoGABt22bRs8/eTjuPnW+xyjFHPFCJ0IKwbfC8HWDnsavKD4hHidZPQPgbFHc+F5p+O9Dz/F7Dl/4eP3XsG9DzyB3/+Yo5P4/HLs5idJ5bV6K3zQLEHnYgh22XnewCE1g6YBDYlGu8dWmTh+cAfM+nEqHvs8CynZHZEYx/czOLeaCLbW/VGKDxo63CFKsWWTifL7L/x3EZYv/gf33P8wXnxpvNoanZI7LV1a6EVqb4Goy56JSHQ5bJTbtTuW5C+SihY8muyky174hsJCzYfDUx3ad3DMt7CwWKMUbyjyOkYpZm+fZcbvzoYWl3syQ/4GHPrylJerk2YebOjtMGBbbN1vS62zp596HE496RiccsbFWq9qh8KkniUnodxTruflPGaF5KHnFcrKyrQyN2hSeCur0btDAi45YUssnfU5bn8nEXEZXZGUWCW/Y/g6RvB+yyjFEydO9EUpDm4kRFqP0lLdXFIcL0I72ZaJ2WTyz3caZ/AlXvRkrGQ8zshIV4PkjT/Z5gDYu5j+5Qyce9YpePLRu3Sy8ZdfZ4rHS1Id1ZVzUIeGzj1bh5nCJ/nPaxAbqI6TG3/pIvw0bTpm/uuFK6ujGKFXTKZuYw9EsL3V2h1JDFYbEWqHcsYg+9TPgTp+8qfzk0OaBusKT685jCyI4rVe8L0xdKDp6el156ul4QzaPBt0TMdjrQ9ST1hXuKSYw8b+ORXm+efc+Vp/XnvpSey2y476LqQM0efiGX8d5Z4T8v76qzL/eY1DiR2IfSR4V2PGJ//D34vXoSojDymuSl1FufF1rNYmQ6gumwwihzSyNfmyKTqIeX//gxtuulsN/dsZP6gx86INmhf4iyUlxmHGIjfemt0JM5b3QXJC6HMoBpsX7N2zt/L4U8/j2hvvxF33Pa6LHeg4DJofuDx4/po0TJrXARP+7Ic0V2zVsSZ3KgQdC1tdbDklS0vJOJTmC4ZyQFI6KuKT4RIH09i/JId1yks2qM3w2QtO1BvUDzoW9l5YxziHYxxK8wXrVFxiMrzxbum1J9TUMU4PcFqgqKhEF2r4l69vbsSEUzFoWaBj4SrvxnYoHOs/4ID9MGXKFEyd/pVO1j/1xCP69LeBQWsC61bgcBfnxfj50KH74OorzsJlF5yKvr3zUC4Nr83tWBoc+t7AIFqw25zf7jhZPXnyVBx25LE4beTZOPb4U3DlqGul5e220jnokRQ85i5MGt0c+PXpWlxN5CAj25Lzv12uFIZfe14Dg7rBHoorMQEXnHsqjjvmKHTu3Bm/zZyDLfv0wO47b6cLLkJsSW2Mu1Db082B71PQc/G/UxpuJvS9QWyhOi6szZHS0txo166tUHuhdsjOzrFkrghDdsdg6HuutGH1dQIf/OST74zXxZhejOelNw+p2BsD3oh4Dq4gK/N4dMUmeX744/ZFAp6bq42494NDMrzWQJ5BZOCzf3vuviN23HEH7bX/+99ivPPeZ/hs8jfYYYft0DYnPei3JZpd6HsDg0hgtzeL6rZJ6flHFrK7obpCrA5O/MjyFQrjIOgMLr/0HLw/8SWMGX0l7rj1OnwwaTwGDhygN2veQOgUuBzY72S4lJmf/fHCiFFXnK8rxwYfMAjPPfOgzrMwDZ1T+3Y5mPzpBKxdazkAu7Py50GZX+4/L48Zj699h/a44pJzdU9nwqXPPbpvgQ/ffQUZ6ek16Q0iQ7mnDNtvt4048BKlNjk5OPHYQ3HyCUegV69e6CCNMD7GEQQxsBB7I9Vpkxthz3LQ6KHvDQwiglhmawl97yn3wFte7igjhQt9zyEGPh8z4/ufcNW1t2pU4Ucffw7nnXmKLrfmDZ8RjNvLzYQ3bq2vco2d5ObeqVN7venn5XXFoL120xhkdA4eueEzlliiOJYuXTrqg5UaBkey7yh6XOLvdyw8H/NhHv5l/0zIyMk8FxfatGubgxUFKzD2hVdRsLwAqSnJ6NK5I9zuVDCCsr3lbNBw8Nm/VStX15S92+3GoYcMxS677KILn8rExuxrnyp9tulEkdajRg99b2AQKQJtjjdFK2T7Bj12sskaCsO3TirHUdC1uJrIQUa2Jef/QBlvql27dFaHVFRcrJ8D5bXnDQPe34V4o68QB9O7V3csWbZcV8eNuekqnHbSsbh21EXao+GDkqOuuBCnn3qsRqkYfe3l6Nurhz5UvN22/cDnWvy9hnvvuhEjjjgUl158tp6bz7rsvFN/dT68RhKH+x576A4cdsgQ3Hbz1XjikbvFSXXBS88/irXr1qFtmxy8OO4RcThZGPvEfejWLU8jkB95+DCcNfIk7bUYNB7Y9lixerVvFS2f3cvSYWEOD9Ox/7t4aehqP7Ux7mptroZstuonn4LaJf87peFmVn8ZxCR4Q+PNNlNawi+98Czef3eCtsCKpPXsbzE3Z/A78Ab9/YxpOOuM03QYivMavLnX+/1EXFlVoePlD8vN+qvJ72L7/tvg7HOvxD6Ddkdu1y647Kobce3oO7Dt1lvh4KH7Iy+3Cx58+BncdudDcsPJxPrCQn1W5fMvpmtkYoY7OvKwg1FdVY3RY+7G40+OA+OssXX63gefakgP3pg4rHXQ4H2wcuUqPPjIM3j4sbGia/VyNvhe4sXvwO/CobTVa9Zi//32kvSrNT2flUlJCQ7tZNBw8PfYfps+2LZfX/zyyy/6WzLiCR90/fbbb/HI42OlEeDSG/7mgnEqBjEHRsTl2PCQwYPx1usvYdzYZzD6huvwyktjcfTRR+qwDIdgmjN4g1646F+8Pel9nHbKCdKyfxqXXXqhyvjd2YMJC7k/8P31v/z6By65/AY898KraJOdjV69u4NRwIuLSjTcSnwcw9579al4xu4iGCmcZedOT9NWpUvS84ZDR5YmNyJO/NPB8RUU2isRGYe+/C1dpktJSdV01GUviI6I1yRCObc1BOP3i3peOR8nkIPSG0QMfVdOpRcnHH8E8pfmaxy3d999F6Nvuh1XjBqNBx99DkUl5dIT3bzPJBmnYhBT8MpNkMMrL73wnL6YbccBO+CDDz/E119/g112GYg999gZE956RdMUSmubk8ra0tbWdsBxIEkrnHMX3DvKSRHphpHVocsn3Pkd7rzzPnUiBx10kFTGSnz/7XRcfOH5cvMtVUcQrtfCGwVf+csQKu+8+xH+W5KPC849XcOxdOueiy6dO2HbbbZCu3Y5+OHHXzUKcaeO7TWga9cuXTD3z7+1NcseBp0AHQmdVL9+ffQhySFD9teeIR0Lr8XvxBMk3z/n/qXvcUlJSsKeuw9EnHwP9p449NK1c0fsscdAXwgZhpNJxVy5pv7bb6Pp99pzF3F45gHnSEG78Ih9XHbxWdpDaScO5c03J2Dmnwsw9+//sHTZKrEvrvDa/EF2oxJQ0sBgU8EhE076jrriAqxbtxr33H0PPvnkE580GAwb//L4V/DMs89La3+R3tCIVGlBl5aVWq1mG+LjE3R+gDfzELnoN1SXAU3bt++MlSuXWTdXG+rLlz2JG66/Bs+NfRqvv/66skePvhGHHDpMHKYX0778HjO++0l7C35wFdUhBx+oz+1Meu9jzWOLvC44c+SJeGn8W1pfR552ojqll8a/gX/++Rdbb90XJx5/lF7L25M+wjczfpQb0tnqQH78+XeNcPz8i29gp5374+gjD8GKFat0ocCTT78ozmokvpgyXSMds8eyfv0G6UXupxP9jGiwtTiiSy4fjR123A7DDx6MJUulLOQ6x7/2Nk45YQTGv/E2tt+2n75VcuXKNTqh+9rr7+hSZjpWg00D78+lpSU4/NADkZUpvcvCYkyZPkN6JV5daGEPbBqIzRFQMq5vvwG+KhkA4bCCJIqxMqR3oDbfwZDTJhsPP3g/brrlHuNUDBoFbKzktMnC8888jHvvuQc33nSTT+KMhx56ECNGHCM33B/0hk0TZcusqootapu1q9dhwDsaPoeVQuUN1SUvJTlNbpAlksZemevPt7KyGn1698SPP36PSy65xMcHHnvsMVx00UW4/6En8PkXX4ZUfjoW6jMSMcG5D67g4mofbcWWeyQ3Dl0la6+GPQ3/Q3AcIuOkrg5FycYhMTp15sHzsCdFXV44h64YLZzp2erlJPt2222FI4YfrPMpww4+AN23yMX9Dz+NcklHfQ67ETwfdXkNzF8n6Hla2dgzMg6lYWBd6dWjK4YN3Q+LFi7E6xM/QUZGppYnba0u0Kmcc9ap+Eh6/9Omf4Vkm12J8cjvlSq/GxtYtpPV4RcUopuUlGJ6KgaxAe2pZGbi5BOPwnfffyetsGE45thjsWDBAl8KC1tssQXGj38Zv/0xRxzPrda4v9gpb47paW5prRVbN8QgiNOgPUsrjjdbvbMFIBLdKmnN5+X2wOIlC+U67GPX9edbuK4Qv/06A4MG7aXDeY8++iiGDBkivYbxyM7OQlGxFz//8of2SmIF7J0ccfjBaJOTraFzJr77kX6zkBVGBlEBnzlypyaic8dsacxU47/8lRs9b7I5eioJWTntxlA5kAh/t52TQVZYY0tGxVTpMh96yDDxdN/qenUDg0ihdiWt7r32GIjTTj0Tv/w2E6+MH6/PQkybNl3TXH/99bjttttxyWVXY8LEd/T5CEa0ZsVgazjDnSFGH6+td/L8RFlKairShJ/oSnSUN1SX9t++bQdxGmU6fxAoq0+XjvT4E45Fl07txTHl4qWXX8ann03FZVdcjanTvsTgA/bTd5DnL10WUzdsfuc5f/6F336fhVmz5+kqMeNQNh94Hy4Xw1i1phjrC0s22qEQ7C1yififf/6pQ8fsgfrv7SQ2fPiyLfY4A+/7liy8X7DkopuYZCbqDWIMYpvuzAz8t3gxDjr4UKRlZOPTTz/F+++/j/SMHIw45mStDJygbs7DJ+xhcbXVpRefj759tkRFdTwOHDIcL7w0XlducZKcr8+OVdAp0omaYaymAcuccyebe2XXxsBYg0EMwpoLYIv41lvvwr0PPIoXX34Nd937oA43UeZvOTVXsJfSr29fTJ48DXvucyCefmacrrJi78vcpA02BrFaB4z1GsQseHPlvMLs2XPw9Tcz9I2J7Hq3BHDSe9afc/HwI09aw2/iTMwQkkFLgAl9bxBzCLQ5gjdga+6OklCbrKEwfAWPo6BrcTWRg4zsag2HwnhXXAkVKOODhRw+YoszUM+Sy15TGRhEAT4btNudkoMtk3wKapf875SGW5jQ97VhkcOF+27egw8GMYvqcKHv67dJDdntwLfrsge0fn2hPhVOHsOAFxWV6jMjtTrOuv5jLs/lsl4e83x+fjBxAjsRLlcSLr7gPOy99yBduROYJvw1M/Q9ey7GtRg0PsKGvhfa2HoULLOojtD33GphlxsYRBN2e7OobptUinfgKdXqMgQ4X+r1+68z8P47b2D58uU6BvzaK8/h8ssu0qfbpcmFysoKJba+qMuJdT6jVVVZiaLCQlx7zZW447ab9EFApmc6vw4/a36y5/MZ1D366CMwoP/2+kwNz8EosdyHv2Yh408MogXpHTvaHGkj6hERKheSf2FC31sULsQx+cbeDaKCsKHvLaov7LYT309+OUOyrF61GjvtuAP23GM3rC/cgLJyjw5PlZWVobikGB07dFDi56LiImmZJaBT54761H+cNMUY5p1Dcp06ddDllXwav3PnTujQvj1KSkv0M59o79ChnfDa6fBXWZn1vovUtFR0ze2C9Ay3nt9+nX4KF/rewCBSVDrYm582th45EWUm9L1BzMFuc4F252STNRSGH6hrHcaJ8Vfil19/x9WjLtc5D/YmSAxmeeftY/Dgg/fg9ltvwovPP6Pp33v3LZxz9pm6v+vOW7HrLgOxZd8+OOLw4eJcXHj9lRdx9pmnY9xzT+Gaq6/QobT7770TL8jnY487Cttvu50Gwtx9913x3TdTccD++2Lypx9hhx0H+CIC2K+59noNDBodamNWXQihjahH/O+UhlvLWEpjYLCJYMyr62+4Gf233w6nn3qS3vDZazjx+GMx4qgjsPdee+LIo09Al86dcdGF5yJZeiUvj38VPXv0wVWjrsP8f/7BV199g3vuuhcnn3SM9nLOPus87L7XfjhmxFE4Y+SpOOboIzHkkCNwxx33Y+bsWZrvrrvsrGHhn3jyWeR274vff/tdH0AzMGgpME7FoFVCGlXIzsnGddffjOOOHaFDWewx5OXlUor33vsAk95+HW3atsHff/+Dl8a/hvEvPodPPv0Ynbt0Bp8spjPIzMlB9+7dxNn0wPsfvIM3X3sZJcXF6NdvS/yzYJG+kc96MyL06f+nnn4OX0yeil9++gbjnn1SHRnnYwwMWgqMUzFotWBYmImT3tUO+x677arDX6tW8bWsXhx++HAMG34U8nK3wMR33sVtt9+jzoNzJhweW7J4CRjKYsO69VixYgX+mDkTh0n6I0ccj636bYXZs/9Ety1y4S0rUsfBhx3piPhmxDPPOAv9d9gV++w7CKOuuhwlpaW+KzIwaP6IZ/TUUApYd6wULJN/PnUDg8ZHsL3V2l14m/QRNye+TZdjv3wHO4e0uALrltvuRLt2bfU1rC+Nf1UftPzfJ5/iogvOw7fffoNzzx6pq8VOOmUkOnTogA8//B+++uZbjBx5Ci648Dy8+trb6NO7N14e/wJGnn4KPvv8C+m1fKQ9nLcmvIVTTj4Oe+y6q07SP/f0E/jyq6k479yz9Fo+/t+nYOwsx2v2lYeBQWOjtj7Y7U5oI+uRYxrZTOh7g5gAW/LZclM//9xTcdSIE3RoKgh12KRCjHxjQnZz5RefK+nduxeWLl2GDYVcEgwM6N9f3563fHmByvfYYzd9NwXnP1atXoOOHTsgQ2x91erV+OOPWRp8cucdd9Cn4f9bvFzO9R9223UXfbthwfIVmDN3nvSEkrHLwIH63QpWFGDt2nU6qd+1a1ekpaVpb2fhosXQx1Fs18xIwNeMugyr1xbpS7ZiKUqxQfOFCX1v0GpQ61ROwUFDh6NNmxyfxEJdNkmw5bSxIbsJPj/CsCgM2sgHEhmZtcxTBgbo42d9qRYhp3Ix8qqcs6y8TN8VYk2sV+sKLw6Zde/WG0vyF6oeYT0MyfezcEVZNVySd7lUQubH6+R3JXid2VnZjtfMFy/deMPV2FDkFafyi3EqBo2CzRH6XuoKwxfbybZMzCaTf77TGBg0NpxszrK7YLLLhVTXgW/T5U2fE/O8yVPOz8lJfJlVon4m3wpTn2LxxYlwqCwlWT5Lz4TpOT+icvnMeGR8Qtmvw3MzDc+TrGmSlMfz0yEFpqvzmn0lYmDQ2KitDw62t5H1yDGNbGai3iDGYG6lBgbNGcapGBgYGBg0GoxTMTAwMDBoNJjQ9wYxB7W7AJsLtDsnm6yhMPxo6lpcTeQgI9uS879drhSGX3teA4MoQG2Mu1Db082B71NQu+R/pzTc6g19H47MyLdBtFBf6PtwtDEhu8NRJLpcQebEjyxfE/reIHqINPR9ONqo0PccH7PLDQyiBbut1VLdNqkkAke+bhaioct3wDjxI8vXIgODqICrt7hzogjqgpy2/tD3TmHIyTftJ4NogHZVX+j7cHLKnPh+ipZuVXWVI99PDc3Xep6FVdXAoHERaej7uuzZhL43iDmo3QXYXKDdOdlkDYXhR1PX4moiBxnZlpz/7XKlMPza8xoYRAFqY9yF2p5uDnyfgtol/zul4cZejIGBgYGBQaPAOBUDAwMDg0aDcSoGBgYGBo0GE/reIMbgZHOW3QWTXS6kug78qOoKj1cdThZEdrlQXflaBWJg0OhosE0GkUMa2eLT0tJhJ0apTEtNQ2qqW47dIbJUkTF4mIFB4yMO6e6MIJvz2104m/TLGbJb09koqrrudHD9PvchMu4bmq+cz+VKkvIwrsWgcSH+QIOjhrP3SOtRfElJEezEsMclpSUoLS2W4+IQWanI6JUMDBof1SgqLgyyOb/dhbNJv5zvgNB0NoqqbnERGEaf+xAZ9w3NV87n1TD9Zg2YQeMiTkyKr3kIZ++R1iMT+t4gxuBkc5bdBZNdLqS6Dvyo6gqPVx1OFkR2uVBd+VoFYmDQ6GiwTQaRQxrZzBiWgYGBgUGjwTgVAwMDA4NGg3EqBgYGBgaNBhP63iDmoHYXYHOBdudkkzUUhh9NXYuriRxkZFty/rfLlcLwa89rYBAFqI1xF2p7ujnwfQpql/zvlIZbPaHvnUMdJwjfTCIaRAt1h74PH347vt6Q3dHSrS/0fUPyFZkJfW8QJVih753tMpK6wLD59YS+50y+dRxI5BkYRAN2W6ulum0yTv7Fx1v7IL5SFHX5X0PfO8u451HD8jUOxSBKEKOzNpvdyb9I6lGc6G5E6PtyR5kxd4NogHYVLqw2KaxNen0hu2UfIvNRNHTJY+j7cPWE1LB8y1FZyWfBWF0NDBoXDH3vWM8iqAt+3QaFvq9JY2AQBajdBdhcjb3xmDubTdZQGH5UdXVzlik0TUPy9e9N882gkUGTop3pLtjulMLaZIBemDTcpLOyqYhDVVW1dJFM59ygcSE2CStSg8+AWzFYFuXl5XC5XFLPTE0zaBzQllxJLu1V0AlEA5vsVOhM1q/fgNTUZJ3tr6oy4VoMIkel2FFmZibWrV0rNtaAtk4LQ0JCAhYt+g/dtshFhbdC65qBQSSgDXnFljp1bI+CgoKo1bO4vO59Q6yVmccnJMIlmXq85UEejbKSkhJcctEF2HHnnXH/A08iLS0FceZGYNAQiPWxYVJW5sH9996MJ554Gh9+9LE0WlJ9CSzUZZME5e5UN4pLix1l0dLlK39zu3TDkqX/qiMIRCT58rxutxtvvD4e997/OFatXoMk6bVIQl8Kg0BUVVZpGcbp0iODEIitsY5tuWUfHD/iEJw68hxpyFWGOJZI6gLlaSlpiOuS18uhCSTK8YlIlEri8Xp0nCwQnJj0lHrw3NgnkJPTDp99MQ2FhUUhmcQGAq+JXzXcNfqLoS650bXQWLrVajPp6W6cfOIIvPHmW3j66eeR6IoXvr2RUrdN0qDT09woKgmtDNHUrZKKmdu1B5bkL5R0wU4l0nw9Hi/22H0X3HnHLfh8ytf4998lYPBKe8roIVxOm8M2nOCsSwfcvn1buQcVo7xcyjnEdojYumYLm0eXdpacnIT+22+DAf374aijT5T7dxkqIY7Yph9pPXKnilMZuOv+/qsLAhXoxfiD2XT1euMT4lFcVIwhQw7AgAHbIjs7W+da/ODPGm5gjI2JgKQhaCxdXja/KA+4SxDlSlF2KCtNY6W3joPAU/jO4SRrabrkRVRW8iM4To1Q5uNR139969evx+QpX+LHn35FZkaGs80J6rNJrp/nTXdz6tK+UqV1VlpWIt8nVDmSfMn0lpdL3crC8ceNQIcO7SR9gqhJYtGV00qd02TBEBkRH8/haRE6yDdOVw4c5Pye/noVhBrd8OdmWeiQeQN0HfOVzyUlpRg8eF+sXLkaf8ycg5TkZFuaMLqEynyHcrzR+RJR1q0pqzCgvuo6IFgWh3JxAvP/Xoj33v9YeixlSElJiUo9ShD7bFBPhYVEb1ZYXCQXWx405sv/CdJiU11tNYTqMu4+wySHyISipcuu3ha5PfHfkgWaLhCxes2tpaw4dMqhnURXIjJEd3P3NiLRjWZPxa/LcOMecS5VrMg+RPL7NpVuNOyqcEMhhh82DO9PmijHG7D73gfgr3l/6U3TD1NWAtkzfVJSkr6nR3WjUI+0p7KpcyqEpbz5x68j0aVnjcbYd0vUNWVVi/p0TVnVoj7dxi4rro7r3LkTPnr/bXTp0kV5c+fNwy6776M9XraoiUiuual0m6tdcU7FKnUDAwODZgTewIoKizDm5utrHAqx1ZZb4pILz0VRUbGmMdj8ME7FwMCg2aGoqAinnnYShh96iI9Ti+uuuxr9B2yHMo/HxzHYnDBOxcDAoFmBQ0MZGZl48rGHEe+w0ovvT3/q8YeRlJgYNNHNngt1Kyoq65wAJ/xp60tnEIpNDn1fQ2H4saprcTWRg4xsS87/drlSGH5L1LW4mshBRrYl53+7XCkMvyXqWlxN5CAj25Lzv12uFIbfEnUtriZykJFtyfnfLlfy8Qne8FesKNBjJyxZko8qX1rq6GMQ0nPJyMhAmzY5urpJVzhZCYLy5blLS0uRlpam8xnUrbmGAHLSDaEw/Pp0La4mcpCRbcn53y5XCsPfHLpx3Xv186UOhjXLHw+uOrHNx6hyaoobpWWhkzlELOqyxdG5Uy6WLV9SM4EXiJb2fU1ZBcOUVS1aQllxGfE++wzCG6+8AOsVAbVYt24d9j/wEBSsWIGkJJfqlpV6MXr0VTh02MFYtXo1li8vwAUXX64rmDRsuy9fpk1LS8Xdd96Gww87BNeNvhmvvToBcfHWM1V2NIeysiOquslpfOwj3EbEMeJkDadmEx7DtXDvvMWgrmy1Icqdtjp0I8m3OerKZsoqcKtDVzZTVoFbHbqyNVZZuaUX8dlnX+DJp8eqViAuvvQq5OfnIzkpSdMy2nPfvr1wzpkjcfiRx2LgLoNwwP77YJt+W6FSeiuB+SbIDdxT5sFZZ18gjme5xshq7mUVukVPlxENEtIzs8fQK9qJXke+lRXa2yZj95Brlcs8Zdo1tMtjUbeiskK6vllYu361prPLW9r3NWUVTNHSNWUVTHXpNnZZJUiL+Zdff8VBBx2Adu3aiS7w5Vdf43rpXaSnp9ek48N+A/pvh3323gtjn3sRGwo34JSTT5TWeBmmTJuuQTvt+a5eswZXXH4xvvrqW8ycOVt4lc26rAIpmrocLhSH4/MwAaTgMXd+D2SnMPyY1dXNWabQNFHIV2W2zz6KWV3dnGUKTROFfFVm++yjmNXVzVmm0DRRyFdlts8+illd3ZxlCk2z8fnSGaxdux7nnn+Jqq9dtw7nXXAJsjIzpbXNUD9WOiIlJRnl0uvgmD9lHL4hTz465qv6VNTP3NXK/KTgMXcBukEUhl+vrm7OMoWmiUK+KrN99tHG6oYO1hkYGBg0E3D+4/vvf8Qnn36ORx95Akvyl/p6HrXgnEt+/nJ1Ngw8WV5ajK6dO+H332dqi5xP5Zd7K8RBrdUHKrXVLT0TbZP7WuEGGw/jVAwMDJot2DpOTU3B7DlzMHfuXxr3i7xAMF7anD/nYtWq1bjg/LNx/IknorikBNOmf4UH7r0Tjz/6ALbIy8X3307HwJ130l5Kxw4d4XanIScnR4lDOwYbB+NUDAwMmjmsoTDGjnMCn2XhpP1BBx+mDufAA/bDESNOQHFxCRYs+lcc0p/IzMrA1GlfYsOGDdhmm61x2y2j8dgTz6BNTjZOPeVEXY5ssHFIyMzKGWMNLNYS52IYPpoz/BXqoe3yag1KxsiXFgJlsanLCMqZmdliNOsknbACZLF6zaasAmWmrILlpqz85PGUY999B2Fp/lLM/2eB9kwC5dRNSU5BYXEhpkydjk8/+0LfCeUSJ/TTTz/j519/x5rVa/DJp5/pCwiXLVuGjz7+BN98M0PST8Pvv88Sh+Vfthx43uZXVtHXdSGub78B5ASDytIFTIxPgLeinGfyCXwQ5eTkVPkxSx1ksanLcdH27Tph5arl2r0NQgv8vqasAmDKyifwoYWVFeN83XDdKPz8y2+YPHkqkjkBHwhTVrWIsm5SUgricrv1lqTBEJktGqVP4AM9UtiQzjGqy7XquV27Y0n+Il2KGIhYvWZTVrWIVV1TVrWoTzdaZcWXc90y5gb89MPP+OTzL6xVXQEwZVWLaOumpbrZk7HeshdMtmViTml0SZkDP2Z1hSdfPKwsiOxyoSa5ZqEm0RWeKSsfBeo5pRGeKSsfBeo5pRFeFMtK/vmOHdI0+JqFmkRXeM3UroJdoIGBgYGBQQQwTsXAwMDAoNFgnIqBgYGBQaPBhL5XGdmWnP/tcqUw/Jaoa3E1kYOMbEvO/3a5Uhh+S9S1uJrIQUa2Jed/u1wpDL8l6lpcTeQgI9uS879drhSGb51PzyBHPE1oGt0c+JaSHHMXJo1uDvxo6lpcTeQgI9uS879drhSGvzl0E9q06ziGS9bslJDg0vXekk5XH9jlSa4UMMiaBhCzyWJRF3HxyMzIQnFJsQZMC5SRWtr3JZmyqiVTVsHUksqKL93ab9+9sWz5CixctAhJSUlBcpIpq1qKpq7LlczVX/YZfc7fW3v5ZvqgS4hcqCY8sp1iVJfrEhhKWtcn2OX16JKa2/clmbLyURR1TVkFUD26USsrkmpyPN9BJmTKykebQTchPSPC0Pc2GSkWdRstlLRNRmppuqasgqkuXVNWwVSXbrTKqqysFHvvMwj5S/Ixb/58veEFyk1ZBVM0dbV34+RtFDzmzuedQigMP2Z1dXOWKTRNFPJVme2zj2JWVzdnmULTRCFfldk++yhmdXVzlik0TRTyVZnts49iVlc3Z5lC0zQkX+71DHLE04Sm0c2BbynJMXdh0ujmwI+qrm7OMoWmiUK+KrN99tHG6sZbKQ0MDAwMDCKHcSoGBgYGBo0G41QMDAwMDBoN8dXVnHyxk23tsVMabk78mNUVnnzhsLIgssuFmuSahZpEV3imrHwUqOeURnimrHwUqOeURnhRLCv55zt2SNPgaxZqEl3hNVO7MqHviRb4fU1ZBcCUlU/gQwsrKxP6Pjaumbom9L0PsXrNpqxqEau6pqxqUZ+uCX1fi/p0Tej7IArUC5OmSXSFJ188rCyI7HKhJrlmoSbRFZ4pKx8F6jmlEZ4pKx8F6jmlEV4Uy0r++Y4d0jT4moWaRFd4zdSugl2ggYGBgYFBBDBOxcDAwMCg0WCcioGBgYFBo6He0PdyECJXCsO3VOTYOgiRKzWBrvLCysgOL1cKw7dU5Ng6CJErNTNd5YWVkR1erhSGb6nIsXUQIldqZrrKCysjO7xcKQzfUpFj6yBErtTMdJUXVkZ2eLlSGL6VXhUVTml0c+D7FESqByFypSbQVV5YGdnh5Uph+JaKHFsHIXKlCHUdQ9/rsrGERCQmJqJKzsDVB/Y04cIjx6quJAgbSrolfl+SKSuLTFkF65FaUll5Kyqxv4a+L8DChf9uUuj71lZW0dYNG/pe1Gtn8p3kpPgwshjW1VDSNr7KNkK3OX5fU1Y+WZR1TVn5ZBuhG5Wy4l7azvy/ybrUak1ltRl0Teh7H7W072vKKpiipWvKKpjq0jWh74OpKcqKFE1d7d3YvQ1JwWPu1Ds5UBh+zOrq5ixTaJoo5Ksy22cfxayubs4yhaaJQr4qs332Uczq6uYsU2iaKOSrMttnH8Wsrm7OMoWmaUi+3OsZ5IinCU2jmwPfUpJj7sKk0c2BH1Vd3ZxlCk0ThXxVZvvso43VjbdSGhgYGLR81La2DaIF41QMDAxaPOhMyssZWiROh2kqKip8EoPGhnEqBgYGLRp0KDltctCmbRu8+vI47LbbLujYoYM6F4PGhwl975cFkV0u1CTXLNQkusIzZeWjQD2nNMJrpWXln5xlq58Ty36dKiHymYb7DYWFKC0tteRRLCv55zsOlvM6K+Q6xj3zBPbccw88/MC96NOnN7xery99IAXrKtWTb3R0hddM7cqEvida4Pc1ZRUAU1Y+gQ+NoFsmumVlZUhNSYXbnSbHHhQWFWqEWy4rrayqRGVFpT7TcPWoy/Djz7/gow8/QW5utyYJfV9W6sX1118hzqQX0lLTMHTYkejYqUNE+UZTt7nalQl970OsXrMpq1rEqm5rLasl+Utw7lln4q67bsWzY8fhsOGH4MOPP8HFl47CTjtsjx9mTJfzuNE5Nxcff/QOJk16H/fc+wC27LstClYugYsP0FVV6zyH3J3gciUi0ZXEuyk85R69qXJ5KvPjMa8zOysbJaXFIde8saHvlxcUaI+KK5RycrJ8stgsZxP6PogC9cKkaRJd4ckXDysLIrtcqEmuWahJdIVnyspHgXpOaYTXysqKjmDPPXbHjTdei0MPOxpXjLoOg4cMxzFHHYGLLzwPW2/dT25KpThyxBHYIi8XxcUl6kSGHHQg9tprVzl2weu1hssOHnoQhg45UBxBCso9HvTbakv06NEdRxw+HD179MB2226jDmvgzjvpTY0OKPSarGuVf75ju1xItszMDLRt0wZt2uQEyPw6des68qOqK7xmale2fpWBgYFB3fB4yvWmP2/uPHz/44866b1y1Sq8NXGS8A/B9tttLzcYqKOI54N0ZWU44/RT0bdPH1x/3RU45aTj4a2owPPPPYV99hmE3XbdBZMmvo6Cpfm45ZbReOv18diwYQMOPXSYTqyvXLkKd942BjvuOEDnQQxiG8apGBgYbBI4HNVBHMmyggKdiLfG/OOwJD9fHcmsWbN1+Ob1V1/HokX/IiMjHQ8+8hjuv+8+PPX0czh0+DBccN456L/99jjrjNNx5dXX69zL4CFDpFdTjDcnvI233ngLpaXSw0lKxp/ivAbs0B/ff/eDxvUyiG0Yp2JgYLBJ4ET86tWr0aljR533oJMRn4KePbpjyZJ8SVGNBHE0ickp4iwSVCctLQ2uFLc6Ha4Ea5OTjaTkJLz73gd49+03UFhYKKk44AN1HJk5bfDkU8/izrvvxYfvT8SMb79DSmqKOjEOm/kpHOqTG0QPJvS9ysgOL1cKw7dU5Ng6CJErNTNd5YWVkR1erhSGb6nIsXUQIldqZrrKCysjO7xcKQzfUpFj6yBErtREusnJyXjjrYno0bMHdtphAFasXIkO7drh5JNO0Mn6v+fPB8fcKzxcIebRM/FcFjG6bQIWLFyEOPnIYbSDhx2OffYfiilTpyFZeiYWqsUBpYpjGYutt9sZmdmZuOjC89QhUcbzl5SU6FJh6zpVScEhMg65MU3NdWuaUFLw2DoIkSs1ga7ywsrIDi9XCsO3VOTYOgiRK0WoG89up50SEoR4zH2CK0ROio8P5ZFiVZc8jaDpKKtbl9Tcvi/JlJVFpqxC00Sim5KShl9//R133XU/3pv0Fm6/9Wb876N38cabE/DWhElYv64QK1atxv/+9yEOP+xQ7aW43elyXhfSUlPRuVNnTHr3A7wujunPuXPx1FOPYdH8OWjTpo1OpmdmZKCktAxPP/EIZv7+A8aNfRKp0sN57fWJch639Faq1YGNuupyJLlcKC6mo4E+H7NhQ5EOzd11563Ya889tBfFa25u5Uxec7WruJ69t/G5oFqot+GJE6yVHvT4gaBHSk11S6shdHlfrOpy3XynDrlYvmKJdM2tLrkfLfH7mrKqhSmrxtctKS2CR3ohGT4nUCpOgENidB7UqaysQE5ONso8HnjLrYcMPXLMZbKrVi/TyX72KDp0aK83K8rYq+HwmMdThnKR0WFweTCHw9Zv2AC5xcp5rXNx7mXF8kWYPXs23nv/E7Rtk4OFi/5Djx5bYPghQ1GwYiWGDDsC6eKEiOZWzs3VrtjgiMvt1ifEqRDx8kUYAtnj9ciPGarsTnODL5Cxn5iIRV3+SLldumPJ0kUhPxLR0r6vKatgmLKqRWPqsidAHsEJezoI6paKYxBBzfk1bXUVunbuhsX5C3VZMfV0PsYHPqeSIOnKveV6rsBzExnpGTX5bthQiBtHX4e1q1dg6dJ8PPzww1i2bDmuvPJyjBx5Bt6a+B6mTJ0uN8iUkGu2IxbLubnaFR8sNaHvhRSaJgr5qsz22Ucxq6ubs0yhaaKQr8psn30Us7q6OcsUmiYK+arM9tlHm1OX8yP+oQ9+ln+qqxP1wqOcRCdBCd91wpsk05Ln12UaPZ/wNC2PA86t8oB83eluPP3MWBx9zDF48cUXkZ2djX79tsIXX0zGNttuj+lffqW9HH/6QN1AUvCYuzBpdHPgR1VXN2eZQtNEIV+V2T77aGN1zeovAwODZgc6n1Wct/nkc4wePdrHBSZOmIBrrh+trWbe5Aw2P4xTMTAwaHagw0hLS8X4V17DOeecp7zu3bujV5+++PyzybpCzTiVpkFCVnbbMb7jIDBwGMc3Obbn9OMkuZLgrfA6ymJRly2XzIxsbChcr91rO1ra9yVMWdWiuZcV42TpvpLHta9urfu1r0C5nNsuaypdxt1Kd2di3fo1ms4u39R8CT5tn5OTg+7d8nDiiSfhpfF84HKR/hZ16QZSaygrf3raWTTrEefKTEBJQaxesymrWsSqbrTLKlH4azesR1Zmpq6U4vwChdzSUtJQUlai49h2cEKV18NVVHZpU+ny5tapYy6WFyxxdMANyZeT/6UlZfjmq8/x118LcPqZ50iZpgWV52b9vgFJ+BumpaSKbmnIby+nld9XdEXfK7ZhP7WWlW/1V0hZ1aNrz5fXXVpWhoKCFbrKLi3NDZfoR6MeMaCkCX1PtMDva8oqAM20rMirKK/AkCH74bxzz8KatevlJlJhJfXJeQ77TcWS8aAu+ebXJYtzIZVSZvodAlGPLuW8yfHGZZeVl3vRq2d3adWvx1opI/9T/DWoQ3dj8t3o76uHgYn8CWoSBiCQ5yxngEa+o6QhuhbPt5dr46KF+IQ4PPzI45gx4ydkSiOlIgr1yIS+9yFWr9mUVS1iVTeaZbV+fSHuvGMMdtxhR4y5/X7JqwLxcqNpzpCvFXILjBTsTdBZcYgwGudvKvDbOPWOGgJGHugoPd07b70ON4+5DV9MnopEF1fs+RL4EGk90p5KXve+/B2CQGGwsv3kkrEoFzs9IBOjuhxnzO3SDUuW/iuVP7glE6vX3FS6pqxqUZ9utMqKD5cN6L89brjheoy59V6dlHYaMjKwwLIk7OVoUAu+odPj8eLxh2/HMcefog+r6nBqACKpC5RzqNBYqYFBDII3gO223Rp/zJyjzso4lLrBG5xxKHWDDqSqqhLLClZprDYO3UYDxlINDGIQHFbrmtsVy5evCOkBGRg0FLSllStXo1PnDsapGBi0NnD5sOmhGDQ2aFPRciiECX2vMrLDy5XC8C0VObYOQuRKzUxXeWFlZIeXK4XhWypybB2EyJWama7ywsrIDi9XCsOvPa+BQfTgZHu6OfB9Cj67DJUryRbPUMYhlGDtrRDHAXwfcWxOo1Xa+Eoxqkuexh0KI+O+JX3fSHTJM2Xlo3p0yYtKWQnFx3HYy7gWg8aG3PjF7jbZJjfSnuMT4viEZDBpHH/Zc00ylzCGyEnhZLGqK3xO5HEfKmuB35fUUF3hm7LyyZqorEhy2lYNtnwZHn9DYaFGJS4sLNLVduT75SQ+0FdUVBzVIZ2WhrA2Swpnrxthz1zaneDOyB7DR+4DiT8OX3gjvxjKK8r1c1Aa+WEZ/tgfBiBQFqu6DHuQkZ6FtetXqyEGyqKZrymrlq0brbIqLSvFoEF7wFNehfyly6Rl2Lom61mWfL9Kz+7dcO2oi3Hg/ntj3713x4+//K5vdeRCBj4YyAcf999/EI475nD89tsseCv4cKhZBRYOfHh2550GYPasmfj7nwVaVoF2F2k94rNaJvS9kELTRCFfldk++yhmdXVzlik0TRTyVZnts49iVlc3Z5lC0zQkX9nrCVon+JzOTjv2x5OP36sv6fr7n0Xo1as7Xhz7sIaradMmGxNeH4vkJBfat2uLnXbYHsUlpVizZi1KZM8bXnFJCdasXadP2fNlYVymvW79BqxbZz15b72KuJVCjEutzMH2dHPgW3pyzF2YNNzM0hIDA4OYAnspfDr+0GGDxQmsw/kXXYNnn3sZo667TV9HfPRRh+K+u2+UFnUiHnv4TuR17azO4qH7x2DKp2/jpBNGqGM59aRj8MX/3sK7E1/ArgN31MCTLz73MJ4XxzTlswno2L5d63YsUYJxKgYGBjEFDrHkZGeic+eOyM9fpmP8fHf9vHnzsUp6Im53Gj6f/JW0jIHnX3odBStXoWuXTvj62x8xZfrXOHz4QTh46P44WZzL2HGvYMZ3P+OqK85DZkY6Mtxu7d3ccONdWC+OiPMABo0LU6IGBgYxBQ6hFBeXorCwENnZWfo+ek7G87htTrY+vJe/dLnOM/388x8oLeNEfRHemvg+5vz5t47v9+7VUyPzXnj+GThk2IHiULLE8XRERVWVOp9vv/8Z5d4KnXw2aFzEc3LFTnyUnw9eMZqofwLGKU04fizqqly71WFkPG5B39efJhzflFUwNVRX5dEqKzlvawRv9J7yckz/coY4gi649ppL0KtXD9w8+kpdYD3ju59QUeHVSeGttuyF1JRkeCuqkOxKgsvl0mGxf/9djJSUFDw7djxGXXsLbhxzN+Yv+FfkifBWVkhvJalVOxSddKddhrG9cPyNsee4gbvu72i5OuEi3U4mlMNgiAbXJHPiK0QmiEVdjtOmpqRJ66VEJ5TsaGnf15RVMJpbWbF1ftkl52OxtMh//Ok3JCW5fJLWAZYrV3YdfeQhOOvMU5THG9otdz6Ab6Snsd02W+Gh+29DkfRmZs7+U3smZ593JQYP3gdnjTwBJ59+ka4IO/qow1T3rQmT8MHHk/H4I3fg40+m4PkXXtMgna0NnGs6W8pz2pRp+HbGj0hKTvJJfIiwHiUkJiCuS14vObTDejiGS8s8Xo+eKBD8wdPT3CgqCY1kGau69KC5XXtgSf5CSWdfntnyvq8pq0A0v7LicM6No69FYZEXP/z4S6tzKgTLp7S0TIlgEaWlpSFZboRcOsznVlhuLF+2ujMy0tURcckxj7kk2ePhez+g7xNh76SwqFj3rdGhEHQq5559GiZMeAOTp0yXskz2SSxEWo/cqWmI57iknVg5rDeL8WGWULk/TTh+LOqqXArJST+a+frThOObsgqm5qar8miVVUilbl3gTY03/7Ztc5TatMlR50B+ksuFtvK5TU62TuJzvoXllpqaghzhsbWdnu62dCUd3wZJXo6ka60OpRZ0DrQxsUub3ZHqtEke12PPZqLewMDAoNUheg0W41QMDAwMDBoNxqkYGMQ0OOUZEAXWkKEIaHMgLrdbH8ecODbGCZlyr0c+OUzIpLlR7DiZE5u6nFDt2qU78pcu0nR2tLTva8oqGNHSjVZZcaJ+9A3XYNXqIsz47ke4WuFEvUHjg4seLjzvDLz/3ruYPHWa40R9JPUoLTUNcd169ttkpyLqSE1xo7SsWI43LeOm0mXl79IpD0uXL9Z0drS072vKKhjR0o1WWdGpXHnFpRgy+EAszl8KPpNhYBApGFCScdKuGnU9vvrm2xCnEmk9SkkWp9Kz9zYhTkU6SkiIZ8x8US73hHgseqTUVMnY6eX4MarLh3U6d8zFsoIlunIhEC3x+5qyqkVzLCs6latHXY70jGz8PnMOXImJPomBQcPBwJrHjjgM455/AdO//FqcQGhPJbJ6JE6lvuGvsOuRN6KLFEu6rPy5XbpjydJFIZWfaGnf15RVMJpbWfmHv9auK8X3P/ysT4obGESK0tJSnH/u6XjnnXd0+MvJqURSjzj8ZULfCyk0TRTyVZnts49iVlc3Z5lC00QhX5XZPvsoZnV1c5YpNE1D8pW9/GerkM9XMLyIIUOREm2Jz6eonal5Btudxbd99pGCx9yFScPNDNQaGBgYGDQajFMxMDAwMGg0GKdiYGBg0MzBiXG+2KzUU43CEqFSoLwyDtWOM+bRRTzf8xxK1TZySMPNiR+zusKTLxxWFkR2uVCTXLNQk+gKz5SVjwL1nNIIL2plVcU6amBQJ2h/fGc/KoHhO6fi5lOzcNNxVdi63Tp4vbQlK10gGm6TgeSQRra4vv0GhGYpnLj4eCTGJ8BbwSifvkkaP+SEycmp8HjEHYbIYlOXUUzbt+uElauW60RVEFrg9zVlFYBmWFZFRcW49urLsGpNEX748ddWGaXYYOPA9+7EVVTjqhM7Y++hc1Gx8l9Mm1yJtslZ+HK2Gx/82RlpKWJikpZRis8561R89OGHmDb9KySn2J5TibAeJSWlcElxb0kaDJEhPiERLjmBx1vuoMtlZ+koLrFCTwciVnXpyXO7dseS/EWwP0gWq9dsyqoWsaobrbIqLCzGjTdcjQ1hQt/zyWi+04KReP3gOzBKhJ+WmqKrfBoCnpPh4hkN2O8kySsqLkFWZoZ+NogtlJRVY8Qebpx3aT6w7l/8NdOLo2/eGQPyluOOk1fj1rc6YWlZB3EGVb7Q96di4sSJmDxlqv7OgYi0HqWlurmkmMvL7GRbJuaURpeUOfBjVld48sXDyoLILhdqkmsWahJd4Zmy8lGgnlMa4UWrrFhTHUCHcvyxR+CWm6/WHg0rs9frRdeuXfDkw3eha24X/Ux+IPiZ4+7cOxGdUqeOHXD9NZfIzSEVfMMfeQwd//rLT2L9hkLfmQxiBfyFvR4PdhkgjYuSBfAWlqJDpgcXHPgXTj8kDu169UCvdutRURVsTQ22ySBySCObrb9uYGAQ66AD4Iuq3O40vemzZ0FnUVVdpTyt2L5eBtMSHKbje955GyoXh8Nj9rJ4TBmJnxcvWYqbb7tfekhFKC8vV332VPjSK7550SD2wNt4ackayI8pP68bLnc3nHXqFthncH/EZ/QQu7Becra5YJyKgUEzRLU4kcoK6yZ/y02jcM+dN+CGUZfAlexCcUkJLjj3dHUEdAp0GBWS9p67bsRNN1yBcc88iA8mjUdmVibeePkp7eGQXnn+MQw+YBA+fu9VuNNScfcdN+i577j9BnU+Pv9kEENg/6MqPgF/L+Lrf3dCQvrWcOUMQHX2QCR02BPrVuTjj/8y4YrffD+ecSoGBs0UfKVu/+231rcbjrr2Njz42LPqbPhmw/seehIbNhRqj4U9jmFD90dWRibOv+gaPPn0iygpLZUeSIWmqZA9ezwc3uIreFesXIUhg/dFpi/9s2NfRlJSknUHM4gpeMSXbJeXgIEDumLez8vhrc5FUtvecGV3xqrZH+GxsfOwFt3FDjbfSsJ4tmTspOCxdRAiVwrDt1Tk2DoIkSs1ga7ywsrIDi9XCsO3VOTYOgiRKzUzXeWFlZEdXq4Uhm+pyLF1ECJXama6ygsrIzu8XCkMv/a84cFk6e40rFu/ARsKC1FcXIJyT7kOf3FOxD8ExqGxDu3bY+XqNTps9s8/i3RIi+PiPIf2eqQ3Y+VrDZUx/Sp7epUaxAoq5ecq27AOV5yxLVYumInuXVdhyoRvMO6BV/DImKdw+W3z8GPBdkh2Of121m9ttzulsDapCn7NELmSbPEJCYw6aSe+b9iJ7yONH2PtQ+UxqivEd3478Vvk941EV8iUlZ+aqqwoY4BKX2W2IT4hXleELStYibyuXdC9Wx626tsbWTmZKi8ukZ6IOAciMTEBv8+chS379IDLlYQDDhiEJNlXeCt0Doar1rpvkYvM7Ex1NCkpKfhj1hxJ31PTH3jg3kgVJyX3DIMYgbQD4Cn14NZLdsM/v32PLbvNxvOvZuGLP1Pw8nf98NHsLbEGPZGcVO3YGGDwUyebi6gu+HXbtu04hpUimGpfbM/JP34OlHNLTkpGpXSZ2RoKlMWuLpCRnoWSkkJNFyiLbr6mrGrJlFWgvK58K7xeDBq0J8o8XuQvXa7n8IMT6nl5XTQc/ocffaarwU496Rh06dIJK1auxldff4err7oAc+bMQ0lZmUaVnb/gX98zCicjMzMT2dkZeEaHtVw48vBh6NChLVavXIO5f/2Nzp064s233pMe0Hqcf+5pyMrKwqqV0gqe9rX2XAyaFnTuZWVeHDWoA7qmFyOp+g+M/SgDX+X3xuqyTKQlV8GVID2GuFCHwvep7Lxjf8z7ax4W/fufNC5cQXYXWV2I02FSE/reh5b2fU1ZBaO5lZWGvr8+/HMqnPvgkBTnT7j6i0uI/WCvwlPu0R5HgtwYOMm+y04DsOuuO+G60XfgzNNPxNAh++Gc86/SmwDnU5g/hy7Ygyn3luvwGc/Jm5AfnPg3aHp4K6uxdRcXzjmqOwr+/AJj3smAK7MDkhIqdd4r1IJrEfScigl976OG6urmLFNomijkqzLbZx/FrK5uzjKFpolCviqzffZRzOrq5ixTaJqG5Ct7PYEz+NCaLh+WtDzmDd9PHO5yp6WpQyF4E/j199lYsWIlHn7gNuR27YRrbrhDH5xMTU1RHR5npKdrT4R7tkbplALPaxAb4PMgnsLl+OqjT/DrPyWIz+iE5ETOkdFqNg5qZ/69nbg58H2Kll6YNNzM6i8DgxYODmMwLtNrb0zC7Xc9hKeefRne8vKgITWD5oOE+GosKszGewu74X8L+iHVZfVS2VOokN4re67l5aEPv24uGKdiYNAKQMfCXkm6261DZsahNF9oTyEhUX5UF1wu9g0sh8K3OuZkubHv3gOxx679peHgCRq+3FwwTsXAwMCgmcEaurL2dCjseR5+6AF46L7bcMTwYdh2m61wzhnHI69LO3j4pP1mhAl975cFkV0u1CTXLNQkusIzZeWjQD2nNMKLVlmxhoYBJ+r5XArTEZxsLykp0WdMNgbU84dhqQtcDMDzcs/8uPIsEBxqIUUCfhf7OcrKypTP62O+hUVFNXHODILB3si22/TBMSOO1MCf/y1ejIceG4e33/0EB+y3B1KTE/VZpUCwHC1ysL26bDKIHNLIZkLfEy3w+5qyCkAzLKu6Qt/zZnvw0P2xZZ9euPu+x+BOd6N3j+44cP9BePGVt3TVVsi1BIA3BD5Rf8B+g/DdD7+gWr4DJ1ntoCNp264tRhx2MMa//jbOOfMkvPDym9iwoQh8toWOgM+8EJMnfyXfZdOXG/O7nHTCUVi7bj3+98kUPQcdCpc58/yvvfEObr7xKrTJyUaZx4PRN9+NnOysOr9fawOjIlx60UjstOMAPV6+vADPjnsZ/bbqg2FDD8RL8pstWlygCzg2R+j7hFR3+hivl0sSa4lLCjnhU1VZgVJPmbSCQuX8URkeuaKCyw5jX5cB9NLTM7F69QqpLM3jmptK15TVxutGq6zoVPbaczd4yquQv3RZ0BwIb8RDB++LQw8ZgoWL/sNffy/AVlv2xuHDh+J/n01RXd6AeW1Sz608pAXLm7Sff+IJI7DrwAH4/IsvJT8vSrW3YKVnXnz2hTHEsuUGfupJR+PzKV/iovNPx2efT9Ow/GwRM5/BB+6Ndm3b4Jtvf1Bdl6s25D4nizVf2dNR0JmxR0ViOuZBfC+Obd5f/+jy5uLiYnVaI448VOd/9tlnD3Tp3BFXX3eb3DS3w3D5ztO/nKHfyckRtkbwN91j1x3Rtm1bLWc2QAYfuC8G7ryTruD74adfsGbtBm0I6HMqO/XHHzP/kDL/S36TqiC7i6QuqK78JkK20MVKAUvElBzScHPix6yu8OQHCCsLIrtcqEmuWahJdIVnyspHgXpOaYQXrbLiHcMJIuCLmb777kecLb2Hzh07SKX26nCWV27gRx05DI8+eDsef+RO6Y3spTf2a666SANEvjD2IewycAcM3Gl79OrZHYP22hXDDx1cm37/vbBu3QaccfqJeEI+j7rsfH0yXyMay7m9FVZ4l5fGPYqHH7gVe++1m6RfjwMP2Eeu5eQaR8G0/fr1xVOP3Y37774Zzz51Pw4dNhgjjjoEJ504AmvXrtP9kUcMw+WXnodTTj5Wenxt8PjDd+LRh+/A1qLLmGTPPf8qbr3jQTaSNYJyhvTKXC6XOigDC4kJifhz3t/qqPmMUkZGpuzTkJ2VhUJx0PnLCtShBKLBNhlEDmlkM31IA4NmCPYmluQvw6w58zDytONRKL0GtkK327Yfjjz8YFx4yXV48KGnccF5IzFs6AEY0H9bjLntftz34FMoWLEKU6fPwO+/z8bKVatw7NGHBaWnY9ljt51xy+0P4J13P0ZyijWsxRs5HR3ftzLty29ww8336HALW8NfTJ6OseNe0RVmBFciXXT+SEyZ/g0uufwGfScLn6dJTk7WNBxa457DXWl8LaG4DT6U99sfs3DxZTdIK7hSvyPPzx7RQdLyPvfMU3DH3Y9oT4etaQNr+DVVfp+dduiP2bPnaPSDTp06CXVUp/zOpPelZ1m2WcvL/DIGBs0UfCDx/geeRK9e3XW4g+PlfRmvK9GFq6+8AMccczg++WwqZovjmfTex3jumQdxjvQm/PG+6CG22XqroPQffPg5OrRvi2UFBeq0Fi1egpLCEmmFMvhktbaEu+XlYvaseSgTx/HDz79puBgOufgdCsGbXedO7TFt2rf6+e9/Fom+5ZjoUDhxTCfIdDymE+natTP+nDtfzzd7zlxt+bI/Qv5ZI0/E3Q88gTVr1gYNsbVmsCzXrVuHyy4+EwsW/IN27drh/ffew7vvvo8XX3oVF1x8FWb8NDPod9kcME7FwKCZgmFh6EjefudDnaTnMBWHlegtOGR06x0P4LMvpumY+4zvf8YJJ58nPYxvtQeRnJQExm5aUbBSz+VPzx7Hf4vz0bFDe7Rv20Yp1Z2qk7B0LAz/skJ6N926dUWiOKNttuIwVaUOd/mHvghO6K5esx477LAdvBVedO3c0eLLOficDF933Ltndx1WI9iSXr16LbbI66LX26NHN+GqF9Iey8yZczB33nzt6RhYDoVza8eOOATLly9DXl4evv76a/wx5y+89OokvPPepyguqdBwO5sbJvS9ysgOL1cKw7dU5Ng6CJErNTNd5YWVkR1erhSGb6nIsXUQIldqZrrKCysjO7xcKQy/9ryh4Lg1J7X9vQMGevz+x1/QoWM7TJ3+LX785Te8+eozOidy/rmni0Y1bhtzDR64dwyOGTEcr7z2NmbO+lMnwdPT0/DNjB9r0l980VlyA5+L336bpekvPO90JDLooNzY6QwYJp8rzo475kg8eN8YbL21OJWKCgy2zamkpiTre1s4yf/04/f5hr6S8O57/8OQwfupbq+e3bTHRH5WVoakf0F6XPvh2Sfvk95QV2syPj5Oezbr12+wghaGnWhqPaB50In37b2FlOEW6mi/mDIdn37xLeYvyJeeqFvKm467rgdcfVZpszslbg58n4JfM0SuJFtct579HGy3Wn7QRI0ZVO7lK0iDf0kqpqW4UVJWrAYejNjUraqqRJdOeVi6fLGksxd2y/u+pqwC0fzKigElb7huFNZtKA1ZUkxw8p2VmDG7uC8qLtZWPyeyeWNnr4U3YYJDVlzJpUNYwuccCI+50orHvGkHpk9LS9NVRDpM5btZ8Lyct2FcMIL5MT3T8KbGGxjz9w+1sBU9/JCDMP2rb/HPgn/x7sQXMXbceF3C7CkrR4KmF11xjhwCixfnwQl49rzYy6GjooxDdUzHlWt0PoGr4ForWM452W6cc8aJmD17Nt6Y+BFS0jI0GKjvJwwLf0DJSZMmYcrU6frbBSLSepSanBZB6Hu5mAaHGW8S3QhDlDe772vKqpaaX1nVFfqeoJPRtzEK6CB4A2ZvgOchn9FneRMmkef/zDR0ADwfHQDnJ0LTsyfkkuNkTZ8qjofn8O/1fNrzsCbd6Qx4vsC5Dt748nI748yRJ+KQgwdLb+gHfPb5dD0HdZgPj6nL/P3n8PdomMbvSJkf5dwbyM1bbKldmywUF60XR1+K/IJ18vvV71AIXVK8Y3/89dc8/Pvvf1a5BthdZHXBhL4PQkv7vqasgtHcyqq+0PfNAexdcJkzQUfm7yEZRA4+F5KYwNcaWD3FjYW/p2JC3wdSQ3V1c5YpNE0U8lWZ7bOPYlZXN2eZQtNEIV+V2T77KGZ1dXOWKTRNQ/KVvZ6g+YI9Dn/YfA7BWd/LoDHAN3IiLmGTHEog1M78ezuFtUlVsPTCpOFm+pMGBgYGzRC8iccijFMxMDAwMGg0GKdiYGBgYNBoMKHv/bIgssuFmuSahZpEV3imrHwUqOeURnjRKivWUAODKKDBNhlEDmlkM6HviRb4fU1ZBaAZlhXjXV0z6jKsXhsa+t7AoKHg6q9oh76Py+3WW5IGQ2SIT0iES07g8ZY76HLZWToYHtk+WRSrulw3n9u1O5bkL4I9YmesXrMpq1rEqm60yorh5W+8oXkvKTaIPQQtKZ4yVZ8LCkSk9Sgt1c0lxbbQxUq2ZWJOaXRJmQM/ZnWFJ188rCyI7HKhJrlmoSbRFZ4pKx8F6jmlEV60yoo11cAgCmiwTQaRQxrZbP11AwMDAwODhsM4FQMDAwODRoNxKgYGBgYGjYaNCH1vTcCEEDcHvk8h5nSF45MF8y0Z2X55qK6Sgx7Jp9CidIXjkwXzLRnZfnmorpKDHsmn0KJ0heOTBfMtGdl+eaiukoMeqfa8BgbRgM9qHWxPNwe+T6HGLp3ScItPSEhEKDESpdNxLTEEshM/lnU5ueTEj3a+pqz81DJ1o1NWlHEgwbgWg8YHA0NGoy5QNz5BDDeUREH2GvrYdxxCCQ48pVjVtcKS+9PZZdy3rO8rZMrKR9HUjV5ZcTWNgUGjQ9oplj1uuk1yX689uzOyxzB8t534ch7pz6C83KMPeAXJKytFOQFlnrJQmVAs6norvfrei7XrV2s3LVBGamnf15RVgEyouZVVaVkpBu21OzzlVchfukzTGRhECn2fyk79MWvWTPz9zz/ayw60u4jrkTiW+kPf22Q1pGuZQylmdXUTGTebTKFpopAvqbnp6iYybjaZQtNEIV9Sc9PVTWTcbDKFpmlIvrLXExgYND7Uzvx7O4W1SVUIr0eSzfSvDQwMDAwaDcapGBgYGBg0GoxTMTAwMDBoNJjQ935ZENnlQk1yzUJNois8U1Y+CtRzSiO8aJUVa6iBQRTQYJsMIoc0spnQ90QL/L6mrALQDMvKhL43iAZM6PtG1DXh3GtRn64pq1rUp2tC3xs0J5jQ905pGqwrPPniYWVBZJcLNck1CzWJrvBMWfkoUM8pjfCiVVasqQYGUUCDbTKIHNLIZuuvGxgYGBgYNBzGqRgYGBgYNBqMUzEwMDAwaDSY0PcqI9svD9VVctAj+RRalK5wfLJgviUj2y8P1VVy0CP5FFqUrnB8smC+JSPbLw/VVXLQI9We18AgGvBZrYPt6ebA9ynU2KVTGm71hL5PYIIAfi3VHx459nQ5ueTEj3a+pqz81DJ1o1NWlHEgwbgWg8aHRhneZJvcOHuuJ/R9gq5JDpUL1RseOdZ0pSBY+cPIuG9Z31fIlJWPoqkbvbKiszIwaHRIO4U26WyzQpHWo/pC33siCBUeS7obG6K8pXxfU1YBMqHmVlZW6Ps9RM+EvjdoPDRW6Puw9iyOxYS+F1JomijkS2puurqJjJtNptA0UciX1Nx0dRMZN5tMoWkakq/s9QQGBo0PtTP/3k5hbVIVwuuRZDOrvwwMDAwMGg3GqRgYGBgYNBqMUzEwMDAwaDTEc3LFTlWckOGxfyLGJvenCcePRV2VV1c76kczX3+acHxTVsHU3HRVHq2y4qSogUEUwEn2umwvHH9j7Dlu4K77O1quTrjEx2tCnZkJhGgkJiaioqIiVCaIRV2uzElNSUNpWYlOKNnR0r6vKatgNLeyKi4uwaWXnIMlS1fgx59+M1GKDRoFjFJ89pknY9qUL/HtjB+QlJzkk/gQYT1KSExAXJe8XnJoR7UoJiIxIQEer0dPFAhWpPQ0N4pKih0qUmzq0oPmdu2BJfkLJZ19eWbL+76mrALR/MqqqKgIN95wDQqLK0zoe4NGgz/0/YQJEzB5yhQkJ6f4JBYirUfu1DQ+GJmg65IDiZVDn5gUj6QPvNjk/jTh+LGoq3IpJCf9aObrTxOOb8oqmJqbrsqjVVYhldrAoHHA3kZdtheOvzH2bCbqDQxiFGwp8hWtbCEaGDQW2KMI7YU0HoxTMTCIQcTHx2H9hkJkZ2Wiqso4FYPGASfos7IyUFhYGDXHYpyKgUEMgpOlM2fNwVZb9tFJU7YuDRmKhOhQiA7t2mFpFEP/xOV26+PYDOLYGCdkyr3lPk4teIHuNDeKHSdzYlOXE6pdu3RH/tJFms6OlvZ9TVkFI1q60Sorysq9Xox/cSwW/bsU41+dgJTUlJDJUQODjYHlUOJ0ReGC+fNw730PIz6BrwAOtbtI6lFaahriuvXcKoxT4Sy/7wX3Pp4flrIbJaXhMo49XRZq5055WLZ8saQL7aC1tO9ryioYzbGsqqvjUCm9lPvvvR19+myJgpUrdfVOTVrW3FC1WtQlbyLdaimvOIdyqkEMXnNT6TZWWdHOOOTVrm0bfDl9Oq4dfSvyunSBp6Lx6xGX18f17L0Nsw8BPRK7R15RtkM6U7UZO3yrWNRl5e/UsSuWF+RLOqfK37K+rymrYDTXsmLFLioqRLduW6BTp45ISU7WysstJSkVZeXiZMLpyvVU6I0jWN5UulXVVWjbpgNWr1mB+DinspKWs+g3LF/qMt+KEGlT6iaLrmeTdK3bcf1l5S9nr0O+kHxTJN8ylcXFx2FDYRGWLV2O5csL4HanR60eqVOpb/iLIY7tHotGvTFdpFjS5ROguV26Y8nSRboczo6W9n1NWQWjuZcVHzajA6MOYemmi25RGN26W5RNocvrz+0qZZXPoUKnG2XsXXOkuumiW9QEZWXPN04cE991wnPxZVrRqkcc/krIymk3hsJAIthiSJBjPpLvJE9yJcFLL+kgi0VdfuGsjGwUFq7Xgg2U1adLNLfvS5iyqpU197Ji65CT94GUlpKqrUOXyxXEZ1pXUhKShc9z2eWkptBl+bTJbiut4CIkSbpAWaxeMykS3dQmKqvQfPkMieWcolqPEpPM6i8DAwMDg8aDcSoGBgYGBo0G41QMDAwMDBoN8QwDEUrVNnJIw82JH7O6wpMvHFYWRHa5UJNcs1CT6ArPlJWPAvWc0gjPlJWPAvWc0gjPlJWPAvWc0givmZZVXJ+t+vPagyEcLlfjLL8uHfNNwtRATpicnAqPp9RBFpu6XE3RoV0nrFi1vGbCqgYt8PuasgqAKSufwAdTVrUwZeUT+BChblJSCv4PWX2T9fyvoqkAAAAASUVORK5CYII=)

### Version 4.3.0

- New Feature: A protected parameterless constructor will be added automatically to the entities if one does not exist. This is an EF requirement.

### Version 4.2.2

- Fixed: `MIGRATION_README.txt` did not include the `Idempotent` argument for the `Generate a script which detects the current database schema version and updates it to the latest` commands. Also updated formatting so that the entire lines with commands can be more simply copied without having to de-select the prefixed `VS:` and `CLI:` text.

### Version 4.2.0

- Improvement: Configuration and DbSet code will only be generated for Classes created inside a "Domain Package".
- Improvement: Changed underlying MySql provider from `MySql.EntityFrameworkCore` to `Pomelo.EntityFrameworkCore.MySql`.
- Improvement: For .NET 7, `Microsoft.EntityFrameworkCore` nuget packages will be `7.0.2` for the `Pomelo.EntityFrameworkCore.MySql` to install without issues.
- Fixed: Domain Designer would always prompt to save changes even if you haven't made any changes inside the Designer.

### Version 4.1.0

- New Feature: Foreign Keys now refer to its own Association link as opposed to matching Attributes with Association by naming convention.
- New Feature: Added My SQL database provider.
- Improvement: Fill Factors can now be configured from Indexes thanks to the new property on the Index element from the RDBMS module.
- Improvement: `EntityTypeConfiguration` files will output now to their respective relative folders if Domain Entities are organized into folders in the designer. This will alleviate any potential file output conflicts.
- Fixed: Properties on composite entities were not being ignored when they should be (for example for `DomainEvents`).
- Fixed: DbSet names bug fixed which seemed to have resurfaced.
- Fixed: Default Constraint with `Treat as SQL Expression` will now wrap the value in quotes automatically if necessary.

### Version 4.0.3

- Fixed: No longer showing two or more Partition Keys when opening up the Domain designer after updating to the latest EF Core Module version.

### Version 4.0.2

- Improvement: Pattern for Partition Key now defaults to Primary Key by default.
- Fixed: Partition Key management on Domain Designer bugs.
- New Feature: Added support for .NET 7 and EF 7.

### Version 4.0.1

- Fixed: `Column` stereotype values were being ignored for `Primary Key` attributes.

### Version 4.0.0

- New Feature: Upgraded Templates to use new Builder Pattern paradigm.
- Improvement: DbMigrationsReadMe content updated to match EF Core commands in Visual Studio and CLI.

### Version 3.3.16

- Fixed: Primary key issues in deep compositional trees.
- Fixed: DbSet names sometimes reflected the namespace of the Entity it was referring to. Its now normalized to only take the Entity name.

### Version 3.3.15

- Fixed: Cosmos DB Partition Key logic in Domain Designer for Inherited Classes.
- Fixed: Migration and DB creating issues with a ClassA 1-->- ClassB 1-->1 ClassC.

### Version 3.3.13

- Fixed: Compositional One-to-Many relationships modelled as "HasMany" instead of "OwnsMany".

### Version 3.3.12

- New Feature: Support for associated Value Objects

### Version 3.3.11

- New Feature: Domain designer can now recognize Partition Keys when Cosmos DB is set as the Database Provider.
- Improvement: Code in DbContext and Entity Type Configuration has been cleaned up when generating code.
