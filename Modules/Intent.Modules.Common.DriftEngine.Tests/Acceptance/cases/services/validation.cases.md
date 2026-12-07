# validation

A Services field's `Validations` stereotype (Intent.Application.FluentValidation's, on DTO fields), against the FluentValidation validator of the field's own type: its `RuleFor(v => v.Field)` chain, or for a collection's items, its `ForEach` or `RuleForEach`. Each value is `stated: whenSet`: an unset one, or an unticked box, states nothing. Nothing else ties a validator to a field: a command's validator is the command's, and the model's mappings aren't read. Where the code has FluentValidation but no validator validates the field's type, the type states none of its fields' validations.

## verified

`CreateCustomerCommand`'s validator states each field's validations, the way Intent's FluentValidation templates write them: `FirstName`'s Not Empty and Max Length, `Email`'s Email Address, `CountryCode`'s pattern through a `Regex` field with its message and timeout, `Quantity`'s bounds as one `InclusiveBetween`, each of `Tags`' items' length in a `ForEach`, `Code`'s Must validation with its message, and `Discount`'s predicate with its message. `Phone`'s Validations set nothing, so it states nothing.

```json case
{ "phase": 4, "kinds": ["validation.notEmpty", "validation.maxLength", "validation.email", "validation.pattern", "validation.patternMessage", "validation.patternTimeout", "validation.min", "validation.max", "validation.must", "validation.mustMessage", "validation.predicate", "validation.predicateMessage"], "requirements": ["R2"], "packs": ["intent.core", "intent.services", "intent.fluentvalidation"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Shop.Application",
        "elements": [
          { "id": "create-customer", "type": "Command", "name": "CreateCustomerCommand",
            "children": [
              { "id": "create-customer-first-name", "type": "DTO-Field", "name": "FirstName", "typeRef": { "type": "string" },
                "stereotypes": { "Validations": { "Not Empty": true, "Max Length": 100 } } },
              { "id": "create-customer-email", "type": "DTO-Field", "name": "Email", "typeRef": { "type": "string", "nullable": true },
                "stereotypes": { "Validations": { "Max Length": 256, "Email Address": true } } },
              { "id": "create-customer-country-code", "type": "DTO-Field", "name": "CountryCode", "typeRef": { "type": "string" },
                "stereotypes": { "Validations": { "Regular Expression": "^[A-Z]{2}$", "Regular Expression Message": "Use a two-letter code", "Regular Expression Timeout": 1 } } },
              { "id": "create-customer-quantity", "type": "DTO-Field", "name": "Quantity", "typeRef": { "type": "int" },
                "stereotypes": { "Validations": { "Min": "1", "Max": "100" } } },
              { "id": "create-customer-tags", "type": "DTO-Field", "name": "Tags", "typeRef": { "type": "string", "collection": true },
                "stereotypes": { "Validations": { "Max Length": 20 } } },
              { "id": "create-customer-code", "type": "DTO-Field", "name": "Code", "typeRef": { "type": "string" },
                "stereotypes": { "Validations": { "Must": true, "Must Message": "Code must be unique." } } },
              { "id": "create-customer-discount", "type": "DTO-Field", "name": "Discount", "typeRef": { "type": "decimal" },
                "stereotypes": { "Validations": { "Predicate": "x => x >= 0", "Predicate Message": "No negative discounts." } } },
              { "id": "create-customer-phone", "type": "DTO-Field", "name": "Phone", "typeRef": { "type": "string", "nullable": true },
                "stereotypes": { "Validations": {} } }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Shop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```csharp file src/Shop.Application/Customers/CreateCustomerCommand.cs
namespace Shop.Application.Customers;

public class CreateCustomerCommand
{
    public string FirstName { get; set; } = "";

    public string? Email { get; set; }

    public string CountryCode { get; set; } = "";

    public int Quantity { get; set; }

    public List<string> Tags { get; set; } = [];

    public string Code { get; set; } = "";

    public decimal Discount { get; set; }

    public string? Phone { get; set; }
}
```

```csharp file src/Shop.Application/Customers/CreateCustomerCommandValidator.cs
using System.Text.RegularExpressions;
using FluentValidation;

namespace Shop.Application.Customers;

public class CreateCustomerCommandValidator : AbstractValidator<CreateCustomerCommand>
{
    private static readonly Regex CountryCodeRegex = new Regex(@"^[A-Z]{2}$", RegexOptions.Compiled, TimeSpan.FromSeconds(1));

    public CreateCustomerCommandValidator()
    {
        ConfigureValidationRules();
    }

    private void ConfigureValidationRules()
    {
        RuleFor(v => v.FirstName)
            .NotNull()
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(v => v.Email)
            .MaximumLength(256)
            .EmailAddress();

        RuleFor(v => v.CountryCode)
            .NotNull()
            .Matches(CountryCodeRegex)
            .WithMessage("Use a two-letter code");

        RuleFor(v => v.Quantity)
            .InclusiveBetween(1, 100);

        RuleFor(v => v.Tags)
            .NotNull()
            .ForEach(x => x.MaximumLength(20));

        RuleFor(v => v.Code)
            .MustAsync(ValidateCodeAsync)
            .WithMessage("Code must be unique.");

        RuleFor(v => v.Discount)
            .Must(x => x >= 0)
            .WithMessage("No negative discounts.");
    }

    private Task<bool> ValidateCodeAsync(string code, CancellationToken cancellationToken) => Task.FromResult(true);
}
```

```json expect
{
  "claims": [
    { "kind": "validation.notEmpty", "element": "create-customer-first-name", "outcome": "verified", "expected": "true", "actual": "true", "at": "src/Shop.Application/Customers/CreateCustomerCommandValidator.cs:17" },
    { "kind": "validation.maxLength", "element": "create-customer-first-name", "outcome": "verified", "expected": "100", "actual": "100", "at": "src/Shop.Application/Customers/CreateCustomerCommandValidator.cs:17" },
    { "kind": "validation.maxLength", "element": "create-customer-email", "outcome": "verified", "expected": "256", "actual": "256" },
    { "kind": "validation.email", "element": "create-customer-email", "outcome": "verified", "expected": "true", "actual": "true" },
    { "kind": "validation.pattern", "element": "create-customer-country-code", "outcome": "verified", "expected": "^[A-Z]{2}$", "actual": "^[A-Z]{2}$", "at": "src/Shop.Application/Customers/CreateCustomerCommandValidator.cs:26" },
    { "kind": "validation.patternMessage", "element": "create-customer-country-code", "outcome": "verified", "expected": "Use a two-letter code", "actual": "Use a two-letter code" },
    { "kind": "validation.patternTimeout", "element": "create-customer-country-code", "outcome": "verified", "expected": "1", "actual": "1", "at": "src/Shop.Application/Customers/CreateCustomerCommandValidator.cs:8" },
    { "kind": "validation.min", "element": "create-customer-quantity", "outcome": "verified", "expected": "1", "actual": "1" },
    { "kind": "validation.max", "element": "create-customer-quantity", "outcome": "verified", "expected": "100", "actual": "100" },
    { "kind": "validation.maxLength", "element": "create-customer-tags", "outcome": "verified", "expected": "20", "actual": "20", "at": "src/Shop.Application/Customers/CreateCustomerCommandValidator.cs:36" },
    { "kind": "validation.must", "element": "create-customer-code", "outcome": "verified", "expected": "true", "actual": "true" },
    { "kind": "validation.mustMessage", "element": "create-customer-code", "outcome": "verified", "expected": "Code must be unique.", "actual": "Code must be unique." },
    { "kind": "validation.predicate", "element": "create-customer-discount", "outcome": "verified", "expected": "x => x >= 0", "actual": "x => x >= 0" },
    { "kind": "validation.predicateMessage", "element": "create-customer-discount", "outcome": "verified", "expected": "No negative discounts.", "actual": "No negative discounts." },
    { "kind": "validation.maxLength", "element": "create-customer-phone", "absent": true },
    { "kind": "validation.notEmpty", "element": "create-customer-email", "absent": true }
  ],
  "findings": [
    { "rule": "engine/noVocabulary", "count": 0, "note": "Every Validations property the model sets is read" }
  ]
}
```

## contradicted

The validator now limits `FirstName` to 50, no longer checks `Email` is an email address, and matches `CountryCode` against a three-letter pattern written in place. `UpdateCustomerCommand` has a Max Length on its `FirstName`, and no validator validates it at all.

```json case
{ "phase": 4, "base": "verified", "kinds": ["validation.maxLength", "validation.email", "validation.pattern"], "requirements": ["R1", "R3", "R4"], "packs": ["intent.core", "intent.services", "intent.fluentvalidation"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Shop.Application",
        "elements": [
          { "id": "create-customer", "type": "Command", "name": "CreateCustomerCommand",
            "children": [
              { "id": "create-customer-first-name", "type": "DTO-Field", "name": "FirstName", "typeRef": { "type": "string" },
                "stereotypes": { "Validations": { "Max Length": 100 } } },
              { "id": "create-customer-email", "type": "DTO-Field", "name": "Email", "typeRef": { "type": "string", "nullable": true },
                "stereotypes": { "Validations": { "Email Address": true } } },
              { "id": "create-customer-country-code", "type": "DTO-Field", "name": "CountryCode", "typeRef": { "type": "string" },
                "stereotypes": { "Validations": { "Regular Expression": "^[A-Z]{2}$" } } }
            ] },
          { "id": "update-customer", "type": "Command", "name": "UpdateCustomerCommand",
            "children": [
              { "id": "update-customer-first-name", "type": "DTO-Field", "name": "FirstName", "typeRef": { "type": "string" },
                "stereotypes": { "Validations": { "Max Length": 100 } } }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Shop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```csharp file src/Shop.Application/Customers/UpdateCustomerCommand.cs
namespace Shop.Application.Customers;

public class UpdateCustomerCommand
{
    public string FirstName { get; set; } = "";
}
```

```csharp file src/Shop.Application/Customers/CreateCustomerCommandValidator.cs
using FluentValidation;

namespace Shop.Application.Customers;

public class CreateCustomerCommandValidator : AbstractValidator<CreateCustomerCommand>
{
    public CreateCustomerCommandValidator()
    {
        RuleFor(v => v.FirstName)
            .NotEmpty()
            .MaximumLength(50);

        RuleFor(v => v.Email)
            .MaximumLength(256);

        RuleFor(v => v.CountryCode)
            .Matches("^[A-Z]{3}$");
    }
}
```

```json expect
{
  "claims": [
    { "kind": "validation.maxLength", "element": "create-customer-first-name", "outcome": "contradicted", "expected": "100", "actual": "50", "at": "src/Shop.Application/Customers/CreateCustomerCommandValidator.cs:9" },
    { "kind": "validation.email", "element": "create-customer-email", "outcome": "contradicted", "expected": "true", "actual": "false", "fromSilence": true },
    { "kind": "validation.pattern", "element": "create-customer-country-code", "outcome": "contradicted", "expected": "^[A-Z]{2}$", "actual": "^[A-Z]{3}$" },
    { "kind": "validation.maxLength", "element": "update-customer-first-name", "outcome": "contradicted", "expected": "100", "actual": null, "at": "src/Shop.Application/Customers/UpdateCustomerCommand.cs:5" }
  ],
  "findings": [
    { "rule": "claim/validation.maxLength", "severity": "error", "subject": "create-customer-first-name", "messageContains": "model `100`, code `50`" },
    { "rule": "claim/validation.maxLength", "severity": "error", "subject": "update-customer-first-name", "messageContains": "the code doesn't state it" }
  ]
}
```

## every-kind-verified

`RegisterUserCommand`'s fields set every Validations property, and its validator states each: a cascade mode and an exact `Length`, bounds as two calls, `Equal` and `NotEqual` values written as the model writes them, patterns given as a `Regex` field and as a string, predicates, Must validation through `MustAsync` (for Must, and for Has Custom Validation) and Custom validation through `CustomAsync`.

```json case
{ "phase": 4, "kinds": ["validation.notEmpty", "validation.minLength", "validation.maxLength", "validation.min", "validation.max", "validation.equal", "validation.notEqual", "validation.pattern", "validation.patternMessage", "validation.patternTimeout", "validation.email", "validation.predicate", "validation.predicateMessage", "validation.must", "validation.mustMessage", "validation.custom", "validation.cascade"], "requirements": ["R2"], "packs": ["intent.core", "intent.services", "intent.fluentvalidation"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Shop.Application",
        "elements": [
          { "id": "register", "type": "Command", "name": "RegisterUserCommand",
            "children": [
              { "id": "register-user-name", "type": "DTO-Field", "name": "UserName", "typeRef": { "type": "string" },
                "stereotypes": { "Validations": { "Not Empty": true, "Min Length": 3, "Max Length": 30, "CascadeMode": "Stop" } } },
              { "id": "register-email", "type": "DTO-Field", "name": "Email", "typeRef": { "type": "string" }, "stereotypes": { "Validations": { "Email Address": true } } },
              { "id": "register-age", "type": "DTO-Field", "name": "Age", "typeRef": { "type": "int" }, "stereotypes": { "Validations": { "Min": "18", "Max": "120" } } },
              { "id": "register-role", "type": "DTO-Field", "name": "Role", "typeRef": { "type": "string" }, "stereotypes": { "Validations": { "Equal": "\"Member\"" } } },
              { "id": "register-status", "type": "DTO-Field", "name": "Status", "typeRef": { "type": "string" }, "stereotypes": { "Validations": { "Not Equal": "\"Banned\"" } } },
              { "id": "register-post-code", "type": "DTO-Field", "name": "PostCode", "typeRef": { "type": "string" },
                "stereotypes": { "Validations": { "Regular Expression": "^[0-9]{4}$", "Regular Expression Message": "Use four digits", "Regular Expression Timeout": 2 } } },
              { "id": "register-zip", "type": "DTO-Field", "name": "Zip", "typeRef": { "type": "string" }, "stereotypes": { "Validations": { "Regular Expression": "^[0-9]{5}$" } } },
              { "id": "register-referral", "type": "DTO-Field", "name": "Referral", "typeRef": { "type": "string" },
                "stereotypes": { "Validations": { "Predicate": "x => x.Length != 5", "Predicate Message": "Not five." } } },
              { "id": "register-invite", "type": "DTO-Field", "name": "Invite", "typeRef": { "type": "string" }, "stereotypes": { "Validations": { "Predicate": "x => x != null" } } },
              { "id": "register-code", "type": "DTO-Field", "name": "Code", "typeRef": { "type": "string" },
                "stereotypes": { "Validations": { "Must": true, "Must Message": "Code must be unique." } } },
              { "id": "register-nickname", "type": "DTO-Field", "name": "Nickname", "typeRef": { "type": "string" }, "stereotypes": { "Validations": { "Has Custom Validation": true } } },
              { "id": "register-promo", "type": "DTO-Field", "name": "Promo", "typeRef": { "type": "string" }, "stereotypes": { "Validations": { "Custom": true } } }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Shop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```csharp file src/Shop.Application/Users/RegisterUserCommand.cs
namespace Shop.Application.Users;

public class RegisterUserCommand
{
    public string UserName { get; set; } = "";

    public string Email { get; set; } = "";

    public int Age { get; set; }

    public string Role { get; set; } = "";

    public string Status { get; set; } = "";

    public string PostCode { get; set; } = "";

    public string Zip { get; set; } = "";

    public string Referral { get; set; } = "";

    public string Invite { get; set; } = "";

    public string Code { get; set; } = "";

    public string Nickname { get; set; } = "";

    public string Promo { get; set; } = "";
}
```

```csharp file src/Shop.Application/Users/RegisterUserCommandValidator.cs
using System.Text.RegularExpressions;
using FluentValidation;

namespace Shop.Application.Users;

public class RegisterUserCommandValidator : AbstractValidator<RegisterUserCommand>
{
    private static readonly Regex PostCodeRegex = new Regex("^[0-9]{4}$", RegexOptions.Compiled, TimeSpan.FromSeconds(2));

    public RegisterUserCommandValidator()
    {
        RuleFor(v => v.UserName).Cascade(CascadeMode.Stop).NotEmpty().Length(3, 30);
        RuleFor(v => v.Email).EmailAddress();
        RuleFor(v => v.Age).GreaterThanOrEqualTo(18).LessThanOrEqualTo(120);
        RuleFor(v => v.Role).Equal("Member");
        RuleFor(v => v.Status).NotEqual("Banned");
        RuleFor(v => v.PostCode).Matches(PostCodeRegex).WithMessage("Use four digits");
        RuleFor(v => v.Zip).Matches("^[0-9]{5}$");
        RuleFor(v => v.Referral).Must(x => x.Length != 5).WithMessage("Not five.");
        RuleFor(v => v.Invite).Must(x => x != null);
        RuleFor(v => v.Code).MustAsync(ValidateCodeAsync).WithMessage("Code must be unique.");
        RuleFor(v => v.Nickname).MustAsync(ValidateNicknameAsync);
        RuleFor(v => v.Promo).CustomAsync(ValidatePromoAsync);
    }

    private Task<bool> ValidateCodeAsync(string code, CancellationToken cancellationToken) => Task.FromResult(true);

    private Task<bool> ValidateNicknameAsync(string nickname, CancellationToken cancellationToken) => Task.FromResult(true);

    private Task ValidatePromoAsync(string promo, ValidationContext<RegisterUserCommand> context, CancellationToken cancellationToken) => Task.CompletedTask;
}
```

```json expect
{
  "claims": [
    { "kind": "validation.notEmpty", "element": "register-user-name", "outcome": "verified", "expected": "true", "actual": "true", "at": "src/Shop.Application/Users/RegisterUserCommandValidator.cs:12" },
    { "kind": "validation.minLength", "element": "register-user-name", "outcome": "verified", "expected": "3", "actual": "3" },
    { "kind": "validation.maxLength", "element": "register-user-name", "outcome": "verified", "expected": "30", "actual": "30" },
    { "kind": "validation.cascade", "element": "register-user-name", "outcome": "verified", "expected": "Stop", "actual": "Stop" },
    { "kind": "validation.email", "element": "register-email", "outcome": "verified", "expected": "true", "actual": "true" },
    { "kind": "validation.min", "element": "register-age", "outcome": "verified", "expected": "18", "actual": "18" },
    { "kind": "validation.max", "element": "register-age", "outcome": "verified", "expected": "120", "actual": "120" },
    { "kind": "validation.equal", "element": "register-role", "outcome": "verified", "expected": "\"Member\"", "actual": "\"Member\"" },
    { "kind": "validation.notEqual", "element": "register-status", "outcome": "verified", "expected": "\"Banned\"", "actual": "\"Banned\"" },
    { "kind": "validation.pattern", "element": "register-post-code", "outcome": "verified", "expected": "^[0-9]{4}$", "actual": "^[0-9]{4}$" },
    { "kind": "validation.patternMessage", "element": "register-post-code", "outcome": "verified", "expected": "Use four digits", "actual": "Use four digits" },
    { "kind": "validation.patternTimeout", "element": "register-post-code", "outcome": "verified", "expected": "2", "actual": "2", "at": "src/Shop.Application/Users/RegisterUserCommandValidator.cs:8" },
    { "kind": "validation.pattern", "element": "register-zip", "outcome": "verified", "expected": "^[0-9]{5}$", "actual": "^[0-9]{5}$" },
    { "kind": "validation.predicate", "element": "register-referral", "outcome": "verified", "expected": "x => x.Length != 5", "actual": "x => x.Length != 5" },
    { "kind": "validation.predicateMessage", "element": "register-referral", "outcome": "verified", "expected": "Not five.", "actual": "Not five." },
    { "kind": "validation.predicate", "element": "register-invite", "outcome": "verified", "expected": "x => x != null", "actual": "x => x != null" },
    { "kind": "validation.must", "element": "register-code", "outcome": "verified", "expected": "true", "actual": "true" },
    { "kind": "validation.mustMessage", "element": "register-code", "outcome": "verified", "expected": "Code must be unique.", "actual": "Code must be unique." },
    { "kind": "validation.must", "element": "register-nickname", "outcome": "verified", "expected": "true", "actual": "true" },
    { "kind": "validation.custom", "element": "register-promo", "outcome": "verified", "expected": "true", "actual": "true" }
  ],
  "findings": [
    { "rule": "engine/noVocabulary", "count": 0, "note": "Every Validations property the model sets is read" }
  ]
}
```

## every-kind-contradicted

The validator now states each differently, or not at all. A message or timeout is compared only once its pattern, predicate or Must validation holds, so `PostCode`, `Referral` and `Code` keep theirs and change the rest; `Zip`, `Invite` and `Nickname` change those.

```json case
{ "phase": 4, "base": "every-kind-verified", "kinds": ["validation.notEmpty", "validation.minLength", "validation.maxLength", "validation.min", "validation.max", "validation.equal", "validation.notEqual", "validation.pattern", "validation.patternMessage", "validation.patternTimeout", "validation.email", "validation.predicate", "validation.predicateMessage", "validation.must", "validation.mustMessage", "validation.custom", "validation.cascade"], "requirements": ["R1", "R3", "R4"], "packs": ["intent.core", "intent.services", "intent.fluentvalidation"], "language": "csharp" }
```

```csharp file src/Shop.Application/Users/RegisterUserCommandValidator.cs
using System.Text.RegularExpressions;
using FluentValidation;

namespace Shop.Application.Users;

public class RegisterUserCommandValidator : AbstractValidator<RegisterUserCommand>
{
    private static readonly Regex PostCodeRegex = new Regex("^[0-9]{4}$", RegexOptions.Compiled, TimeSpan.FromSeconds(5));

    public RegisterUserCommandValidator()
    {
        RuleFor(v => v.UserName).Length(4, 40);
        RuleFor(v => v.Email).NotEmpty();
        RuleFor(v => v.Age).GreaterThan(21).LessThan(100);
        RuleFor(v => v.Role).Equal("Guest");
        RuleFor(v => v.Status).NotEqual("Locked");
        RuleFor(v => v.PostCode).Matches(PostCodeRegex).WithMessage("Wrong");
        RuleFor(v => v.Zip).Matches("^[0-9]{6}$");
        RuleFor(v => v.Referral).Must(x => x.Length != 5).WithMessage("Not six.");
        RuleFor(v => v.Invite).Must(x => x == null);
        RuleFor(v => v.Code).MustAsync(ValidateCodeAsync).WithMessage("Taken.");
        RuleFor(v => v.Nickname).NotEmpty();
        RuleFor(v => v.Promo).NotEmpty();
    }

    private Task<bool> ValidateCodeAsync(string code, CancellationToken cancellationToken) => Task.FromResult(true);
}
```

```json expect
{
  "claims": [
    { "kind": "validation.notEmpty", "element": "register-user-name", "outcome": "contradicted", "expected": "true", "actual": "false", "fromSilence": true },
    { "kind": "validation.minLength", "element": "register-user-name", "outcome": "contradicted", "expected": "3", "actual": "4" },
    { "kind": "validation.maxLength", "element": "register-user-name", "outcome": "contradicted", "expected": "30", "actual": "40" },
    { "kind": "validation.cascade", "element": "register-user-name", "outcome": "contradicted", "expected": "Stop", "actual": "Continue", "fromSilence": true },
    { "kind": "validation.email", "element": "register-email", "outcome": "contradicted", "expected": "true", "actual": "false" },
    { "kind": "validation.min", "element": "register-age", "outcome": "contradicted", "expected": "18", "actual": "21" },
    { "kind": "validation.max", "element": "register-age", "outcome": "contradicted", "expected": "120", "actual": "100" },
    { "kind": "validation.equal", "element": "register-role", "outcome": "contradicted", "expected": "\"Member\"", "actual": "\"Guest\"" },
    { "kind": "validation.notEqual", "element": "register-status", "outcome": "contradicted", "expected": "\"Banned\"", "actual": "\"Locked\"" },
    { "kind": "validation.pattern", "element": "register-post-code", "outcome": "verified" },
    { "kind": "validation.patternMessage", "element": "register-post-code", "outcome": "contradicted", "expected": "Use four digits", "actual": "Wrong" },
    { "kind": "validation.patternTimeout", "element": "register-post-code", "outcome": "contradicted", "expected": "2", "actual": "5" },
    { "kind": "validation.pattern", "element": "register-zip", "outcome": "contradicted", "expected": "^[0-9]{5}$", "actual": "^[0-9]{6}$" },
    { "kind": "validation.predicate", "element": "register-referral", "outcome": "verified" },
    { "kind": "validation.predicateMessage", "element": "register-referral", "outcome": "contradicted", "expected": "Not five.", "actual": "Not six." },
    { "kind": "validation.predicate", "element": "register-invite", "outcome": "contradicted", "expected": "x => x != null", "actual": "x => x == null" },
    { "kind": "validation.must", "element": "register-code", "outcome": "verified" },
    { "kind": "validation.mustMessage", "element": "register-code", "outcome": "contradicted", "expected": "Code must be unique.", "actual": "Taken." },
    { "kind": "validation.must", "element": "register-nickname", "outcome": "contradicted", "expected": "true", "actual": "false" },
    { "kind": "validation.custom", "element": "register-promo", "outcome": "contradicted", "expected": "true", "actual": "false" }
  ]
}
```

## every-kind-no-rule

FluentValidation isn't in the code at all, so nothing reads the fields' validations: each is can't verify, `noRule`. A message or timeout waits only on a pattern, predicate or Must validation the code contradicts, so it is `noRule` on its own.

```json case
{ "phase": 4, "base": "every-kind-verified", "kinds": ["validation.notEmpty", "validation.minLength", "validation.maxLength", "validation.min", "validation.max", "validation.equal", "validation.notEqual", "validation.pattern", "validation.patternMessage", "validation.patternTimeout", "validation.email", "validation.predicate", "validation.predicateMessage", "validation.must", "validation.mustMessage", "validation.custom", "validation.cascade"], "requirements": ["R5"], "packs": ["intent.core", "intent.services", "intent.fluentvalidation"], "language": "csharp" }
```

```csharp file src/Shop.Application/Users/RegisterUserCommandValidator.cs
namespace Shop.Application.Users;

public static class RegisterUserCommandRules
{
    public const int MaxUserName = 30;
}
```

```json expect
{
  "claims": [
    { "kind": "validation.notEmpty", "element": "register-user-name", "outcome": "cantVerify", "reason": "noRule" },
    { "kind": "validation.minLength", "element": "register-user-name", "outcome": "cantVerify", "reason": "noRule" },
    { "kind": "validation.maxLength", "element": "register-user-name", "outcome": "cantVerify", "reason": "noRule" },
    { "kind": "validation.cascade", "element": "register-user-name", "outcome": "cantVerify", "reason": "noRule" },
    { "kind": "validation.email", "element": "register-email", "outcome": "cantVerify", "reason": "noRule" },
    { "kind": "validation.min", "element": "register-age", "outcome": "cantVerify", "reason": "noRule" },
    { "kind": "validation.max", "element": "register-age", "outcome": "cantVerify", "reason": "noRule" },
    { "kind": "validation.equal", "element": "register-role", "outcome": "cantVerify", "reason": "noRule" },
    { "kind": "validation.notEqual", "element": "register-status", "outcome": "cantVerify", "reason": "noRule" },
    { "kind": "validation.pattern", "element": "register-post-code", "outcome": "cantVerify", "reason": "noRule" },
    { "kind": "validation.patternMessage", "element": "register-post-code", "outcome": "cantVerify", "reason": "noRule" },
    { "kind": "validation.patternTimeout", "element": "register-post-code", "outcome": "cantVerify", "reason": "noRule" },
    { "kind": "validation.predicate", "element": "register-referral", "outcome": "cantVerify", "reason": "noRule" },
    { "kind": "validation.predicateMessage", "element": "register-referral", "outcome": "cantVerify", "reason": "noRule" },
    { "kind": "validation.must", "element": "register-code", "outcome": "cantVerify", "reason": "noRule" },
    { "kind": "validation.mustMessage", "element": "register-code", "outcome": "cantVerify", "reason": "noRule" },
    { "kind": "validation.custom", "element": "register-promo", "outcome": "cantVerify", "reason": "noRule" }
  ]
}
```

## java-bean-validation-verified

In Java, a request's fields carry their validations as Bean Validation annotations on the record's components, which a Pipelinr middleware or Spring checks: `@NotBlank` is Not Empty, `@Size(max)` Max Length, `@Email` Email Address, `@Pattern` the Regular Expression and its message, and `@Min`/`@Max` the bounds. `@NotNull` is Not Empty for a value with no empty form, a `UUID` here, and `@Positive` is a Min of 0, the bound FluentValidation's `GreaterThan(0)` states too.

```json case
{ "phase": 4, "kinds": ["validation.notEmpty", "validation.maxLength", "validation.email", "validation.pattern", "validation.patternMessage", "validation.min", "validation.max"], "requirements": ["R2", "R33"], "packs": ["intent.core", "intent.services", "intent.java", "intent.beanvalidation", "intent.fluentvalidation"], "language": "java" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "shop-application",
        "elements": [
          { "id": "create-customer", "type": "Command", "name": "CreateCustomerCommand",
            "children": [
              { "id": "create-customer-first-name", "type": "DTO-Field", "name": "FirstName", "typeRef": { "type": "string" },
                "stereotypes": { "Validations": { "Not Empty": true, "Max Length": 100 } } },
              { "id": "create-customer-email", "type": "DTO-Field", "name": "Email", "typeRef": { "type": "string" },
                "stereotypes": { "Validations": { "Max Length": 256, "Email Address": true } } },
              { "id": "create-customer-country-code", "type": "DTO-Field", "name": "CountryCode", "typeRef": { "type": "string" },
                "stereotypes": { "Validations": { "Regular Expression": "^[A-Z]{2}$", "Regular Expression Message": "Use a two-letter code" } } },
              { "id": "create-customer-quantity", "type": "DTO-Field", "name": "Quantity", "typeRef": { "type": "int" },
                "stereotypes": { "Validations": { "Min": "1", "Max": "100" } } },
              { "id": "create-customer-referrer", "type": "DTO-Field", "name": "ReferrerId", "typeRef": { "type": "guid" },
                "stereotypes": { "Validations": { "Not Empty": true } } },
              { "id": "create-customer-credit", "type": "DTO-Field", "name": "Credit", "typeRef": { "type": "decimal" },
                "stereotypes": { "Validations": { "Min": "0" } } }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Shop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/main/java/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```java file src/main/java/com/shop/application/customers/CreateCustomerCommand.java
package com.shop.application.customers;

import jakarta.validation.constraints.Email;
import jakarta.validation.constraints.Max;
import jakarta.validation.constraints.Min;
import jakarta.validation.constraints.NotBlank;
import jakarta.validation.constraints.NotNull;
import jakarta.validation.constraints.Pattern;
import jakarta.validation.constraints.Positive;
import jakarta.validation.constraints.Size;

import java.math.BigDecimal;
import java.util.UUID;

public record CreateCustomerCommand(
        @NotBlank @Size(max = 100) String firstName,
        @Email @Size(max = 256) String email,
        @Pattern(regexp = "^[A-Z]{2}$", message = "Use a two-letter code") String countryCode,
        @Min(1) @Max(100) int quantity,
        @NotNull UUID referrerId,
        @Positive BigDecimal credit) {
}
```

```json expect
{
  "claims": [
    { "kind": "validation.notEmpty", "element": "create-customer-first-name", "outcome": "verified", "expected": "true", "actual": "true", "at": "src/main/java/com/shop/application/customers/CreateCustomerCommand.java:16" },
    { "kind": "validation.maxLength", "element": "create-customer-first-name", "outcome": "verified", "expected": "100", "actual": "100" },
    { "kind": "validation.maxLength", "element": "create-customer-email", "outcome": "verified", "expected": "256", "actual": "256" },
    { "kind": "validation.email", "element": "create-customer-email", "outcome": "verified", "expected": "true", "actual": "true", "at": "src/main/java/com/shop/application/customers/CreateCustomerCommand.java:17" },
    { "kind": "validation.pattern", "element": "create-customer-country-code", "outcome": "verified", "expected": "^[A-Z]{2}$", "actual": "^[A-Z]{2}$" },
    { "kind": "validation.patternMessage", "element": "create-customer-country-code", "outcome": "verified", "expected": "Use a two-letter code", "actual": "Use a two-letter code" },
    { "kind": "validation.min", "element": "create-customer-quantity", "outcome": "verified", "expected": "1", "actual": "1" },
    { "kind": "validation.max", "element": "create-customer-quantity", "outcome": "verified", "expected": "100", "actual": "100" },
    { "kind": "validation.notEmpty", "element": "create-customer-referrer", "outcome": "verified", "expected": "true", "actual": "true" },
    { "kind": "validation.min", "element": "create-customer-credit", "outcome": "verified", "expected": "0", "actual": "0" }
  ],
  "findings": [
    { "rule": "engine/noRule", "count": 0 }
  ]
}
```

## java-bean-validation-contradicted

`firstName`'s `@Size` allows 50 characters where the model says 100, and `email` has lost its `@Email`.

```json case
{ "phase": 4, "base": "java-bean-validation-verified", "kinds": ["validation.maxLength", "validation.email"], "requirements": ["R1", "R33"], "packs": ["intent.core", "intent.services", "intent.java", "intent.beanvalidation", "intent.fluentvalidation"], "language": "java" }
```

```java file src/main/java/com/shop/application/customers/CreateCustomerCommand.java
package com.shop.application.customers;

import jakarta.validation.constraints.Max;
import jakarta.validation.constraints.Min;
import jakarta.validation.constraints.NotBlank;
import jakarta.validation.constraints.NotNull;
import jakarta.validation.constraints.Pattern;
import jakarta.validation.constraints.Positive;
import jakarta.validation.constraints.Size;

import java.math.BigDecimal;
import java.util.UUID;

public record CreateCustomerCommand(
        @NotBlank @Size(max = 50) String firstName,
        @Size(max = 256) String email,
        @Pattern(regexp = "^[A-Z]{2}$", message = "Use a two-letter code") String countryCode,
        @Min(1) @Max(100) int quantity,
        @NotNull UUID referrerId,
        @Positive BigDecimal credit) {
}
```

```json expect
{
  "claims": [
    { "kind": "validation.maxLength", "element": "create-customer-first-name", "outcome": "contradicted", "expected": "100", "actual": "50" },
    { "kind": "validation.email", "element": "create-customer-email", "outcome": "contradicted", "expected": "true", "actual": "false" }
  ]
}
```
