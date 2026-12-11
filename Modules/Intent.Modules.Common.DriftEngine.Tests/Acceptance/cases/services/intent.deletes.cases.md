# intent.deletes

A `Delete Entity Action` from an Operation to a Domain class, against the code: the Operation's handler reaches the class's repository (or its owner) and deletes through it, `repo.delete…`. The claim is the association's. `intent.deletes` is an existence kind: a modelled interaction the code lacks is contradicted (R8).

The fixtures adapt the Java spike's `OrdersController`, `Order` and `OrderRepository`.

## verified

`DeleteOrder` deletes an `Order` through `OrderRepository.deleteById`. Traces JAV-SVC-15 (Delete ↔ `repo.delete…`).

```json case
{ "phase": 4, "kinds": ["intent.deletes"], "traces": ["JAV-SVC-15"], "requirements": ["R2", "R33"], "packs": ["intent.core", "intent.domain", "intent.services", "intent.java", "intent.springmvc", "intent.jpa"], "language": "java" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "eShop.Domain",
        "elements": [
          { "id": "order", "type": "Class", "name": "Order",
            "children": [
              { "id": "order-id", "type": "Attribute", "name": "Id", "typeRef": { "type": "guid" }, "stereotypes": { "Primary Key": {} } },
              { "id": "order-status", "type": "Attribute", "name": "Status", "typeRef": { "type": "string" } }
            ] }
        ]
      }]
    },
    "Services": {
      "packages": [{
        "id": "services", "name": "eShop.Backend",
        "elements": [
          { "id": "orders-controller", "type": "Service", "name": "OrdersController",
            "children": [
              { "id": "delete-order", "type": "Operation", "name": "DeleteOrder",
                "stereotypes": { "Http Settings": { "Verb": "DELETE", "Route": "/api/orders/{orderId}" } },
                "children": [
                  { "id": "delete-order-order-id", "type": "Parameter", "name": "orderId", "typeRef": { "type": "guid" } }
                ] }
            ] }
        ]
      }],
      "associations": [
        { "id": "delete-order-deletes-order", "type": "Delete Entity Action",
          "source": { "element": "delete-order" }, "target": { "element": "order" } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "eShop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/main/java/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```java file src/main/java/com/eshop/backend/domain/Order.java
package com.eshop.backend.domain;

import jakarta.persistence.Entity;
import jakarta.persistence.Id;

import java.util.UUID;

@Entity
public class Order {
    @Id
    private UUID id;

    private String status;

    public void cancel() {
        this.status = "Cancelled";
    }
}
```

```java file src/main/java/com/eshop/backend/domain/OrderRepository.java
package com.eshop.backend.domain;

import org.springframework.data.jpa.repository.JpaRepository;

import java.util.UUID;

public interface OrderRepository extends JpaRepository<Order, UUID> {
}
```

```java file src/main/java/com/eshop/backend/api/OrdersController.java
package com.eshop.backend.api;

import com.eshop.backend.domain.OrderRepository;
import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.DeleteMapping;
import org.springframework.web.bind.annotation.PathVariable;
import org.springframework.web.bind.annotation.RestController;

import java.util.UUID;

@RestController
public class OrdersController {
    private final OrderRepository orders;

    public OrdersController(OrderRepository orders) {
        this.orders = orders;
    }

    @DeleteMapping("/api/orders/{orderId}")
    public ResponseEntity<Void> deleteOrder(@PathVariable UUID orderId) {
        orders.deleteById(orderId);
        return ResponseEntity.noContent().build();
    }
}
```

```json expect
{
  "claims": [
    { "kind": "intent.deletes", "element": "delete-order-deletes-order", "outcome": "verified", "expected": "present", "actual": "present",
      "at": "src/main/java/com/eshop/backend/api/OrdersController.java:21" }
  ]
}
```

## contradicted-soft-delete

The controller cancels the `Order` and saves it instead of deleting it: an update, not a delete, so the modelled delete isn't in the code. Traces JAV-SVC-15.

```json case
{ "phase": 4, "base": "verified", "kinds": ["intent.deletes"], "traces": ["JAV-SVC-15"], "requirements": ["R8", "R33"], "packs": ["intent.core", "intent.domain", "intent.services", "intent.java", "intent.springmvc", "intent.jpa"], "language": "java" }
```

```java file src/main/java/com/eshop/backend/api/OrdersController.java
package com.eshop.backend.api;

import com.eshop.backend.domain.Order;
import com.eshop.backend.domain.OrderRepository;
import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.DeleteMapping;
import org.springframework.web.bind.annotation.PathVariable;
import org.springframework.web.bind.annotation.RestController;

import java.util.UUID;

@RestController
public class OrdersController {
    private final OrderRepository orders;

    public OrdersController(OrderRepository orders) {
        this.orders = orders;
    }

    @DeleteMapping("/api/orders/{orderId}")
    public ResponseEntity<Void> deleteOrder(@PathVariable UUID orderId) {
        Order order = orders.findById(orderId).orElseThrow();
        order.cancel();
        orders.save(order);
        return ResponseEntity.noContent().build();
    }
}
```

```json expect
{
  "claims": [
    { "kind": "intent.deletes", "element": "delete-order-deletes-order", "outcome": "contradicted", "expected": "present", "actual": "absent" }
  ],
  "findings": [
    { "rule": "claim/intent.deletes", "severity": "error", "subject": "delete-order-deletes-order", "messageContains": "isn't in the code" }
  ]
}
```

## no-rule

Without the Spring MVC and JPA packs, no active pack has a rule for entity actions over Java, so the claim is can't verify, `noRule`.

```json case
{ "phase": 4, "base": "verified", "kinds": ["intent.deletes"], "cases": ["engine/noRule"], "requirements": ["R5"], "packs": ["intent.core", "intent.domain", "intent.services", "intent.java"], "language": "java" }
```

```json expect
{
  "claims": [
    { "kind": "intent.deletes", "element": "delete-order-deletes-order", "outcome": "cantVerify", "reason": "noRule" }
  ],
  "findings": [
    { "rule": "claim/intent.deletes", "severity": "error", "subject": "delete-order-deletes-order", "messageContains": "no rule" }
  ]
}
```

## java-owned-item-removed

`RemoveWishlistItem` deletes a `WishlistItem` by removing it from its `Wishlist`'s items, which JPA deletes as an orphan. The wishlist's load isn't typed, but `getItems()` is the code's own method, returning a list of `WishlistItem`, so the removal is of one.

```json case
{ "phase": 4, "kinds": ["intent.deletes"], "requirements": ["R2", "R33"], "packs": ["intent.core", "intent.domain", "intent.services", "intent.java", "intent.springmvc", "intent.jpa"], "language": "java" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "eShop.Domain",
        "elements": [
          { "id": "wishlist", "type": "Class", "name": "Wishlist",
            "children": [
              { "id": "wishlist-id", "type": "Attribute", "name": "Id", "typeRef": { "type": "guid" }, "stereotypes": { "Primary Key": {} } }
            ] },
          { "id": "wishlist-item", "type": "Class", "name": "WishlistItem",
            "children": [
              { "id": "wishlist-item-id", "type": "Attribute", "name": "Id", "typeRef": { "type": "guid" }, "stereotypes": { "Primary Key": {} } },
              { "id": "wishlist-item-product-id", "type": "Attribute", "name": "ProductId", "typeRef": { "type": "guid" } }
            ] }
        ]
      }]
    },
    "Services": {
      "packages": [{
        "id": "services", "name": "eShop.Backend",
        "elements": [
          { "id": "wishlists-controller", "type": "Service", "name": "WishlistsController",
            "children": [
              { "id": "remove-wishlist-item", "type": "Operation", "name": "RemoveWishlistItem",
                "stereotypes": { "Http Settings": { "Verb": "DELETE", "Route": "/api/wishlists/{customerId}/items/{productId}" } },
                "children": [
                  { "id": "remove-wishlist-item-customer-id", "type": "Parameter", "name": "customerId", "typeRef": { "type": "guid" } },
                  { "id": "remove-wishlist-item-product-id", "type": "Parameter", "name": "productId", "typeRef": { "type": "guid" } }
                ] }
            ] }
        ]
      }],
      "associations": [
        { "id": "remove-wishlist-item-deletes-item", "type": "Delete Entity Action",
          "source": { "element": "remove-wishlist-item" }, "target": { "element": "wishlist-item" } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "eShop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/main/java/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```java file src/main/java/com/eshop/backend/domain/Wishlist.java
package com.eshop.backend.domain;

import jakarta.persistence.Entity;
import jakarta.persistence.Id;
import jakarta.persistence.OneToMany;

import java.util.ArrayList;
import java.util.List;
import java.util.UUID;

@Entity
public class Wishlist {
    @Id
    private UUID id;

    @OneToMany(orphanRemoval = true)
    private List<WishlistItem> items = new ArrayList<>();

    public List<WishlistItem> getItems() {
        return items;
    }
}
```

```java file src/main/java/com/eshop/backend/domain/WishlistItem.java
package com.eshop.backend.domain;

import jakarta.persistence.Entity;
import jakarta.persistence.Id;

import java.util.UUID;

@Entity
public class WishlistItem {
    @Id
    private UUID id;

    private UUID productId;

    public UUID getProductId() {
        return productId;
    }
}
```

```java file src/main/java/com/eshop/backend/domain/WishlistRepository.java
package com.eshop.backend.domain;

import org.springframework.data.jpa.repository.JpaRepository;

import java.util.Optional;
import java.util.UUID;

public interface WishlistRepository extends JpaRepository<Wishlist, UUID> {
    Optional<Wishlist> findByCustomerId(UUID customerId);
}
```

```java file src/main/java/com/eshop/backend/api/WishlistsController.java
package com.eshop.backend.api;

import com.eshop.backend.domain.WishlistRepository;
import org.springframework.http.ResponseEntity;
import org.springframework.transaction.annotation.Transactional;
import org.springframework.web.bind.annotation.DeleteMapping;
import org.springframework.web.bind.annotation.PathVariable;
import org.springframework.web.bind.annotation.RestController;

import java.util.UUID;

@RestController
public class WishlistsController {
    private final WishlistRepository wishlists;

    public WishlistsController(WishlistRepository wishlists) {
        this.wishlists = wishlists;
    }

    @Transactional
    @DeleteMapping("/api/wishlists/{customerId}/items/{productId}")
    public ResponseEntity<Void> removeWishlistItem(@PathVariable UUID customerId, @PathVariable UUID productId) {
        var wishlist = wishlists.findByCustomerId(customerId).orElseThrow();
        var item = wishlist.getItems().stream().filter(i -> i.getProductId().equals(productId)).findFirst().orElseThrow();
        wishlist.getItems().remove(item);
        return ResponseEntity.noContent().build();
    }
}
```

```json expect
{
  "claims": [
    { "kind": "intent.deletes", "element": "remove-wishlist-item-deletes-item", "outcome": "verified", "expected": "present", "actual": "present",
      "at": "src/main/java/com/eshop/backend/api/WishlistsController.java:25" }
  ]
}
```

## java-removed-without-orphan-removal

The wishlist's items cascade a persist but don't remove orphans, so JPA leaves an item removed from the list in its table (user, 2026-12-11: other persistence frameworks covered as EF Core is). The Delete Entity Action isn't in the code.

```json case
{ "phase": 4, "base": "java-owned-item-removed", "kinds": ["intent.deletes"], "requirements": ["R8", "R33"], "packs": ["intent.core", "intent.domain", "intent.services", "intent.java", "intent.springmvc", "intent.jpa"], "language": "java" }
```

```java file src/main/java/com/eshop/backend/domain/Wishlist.java
package com.eshop.backend.domain;

import jakarta.persistence.CascadeType;
import jakarta.persistence.Entity;
import jakarta.persistence.Id;
import jakarta.persistence.OneToMany;

import java.util.ArrayList;
import java.util.List;
import java.util.UUID;

@Entity
public class Wishlist {
    @Id
    private UUID id;

    @OneToMany(cascade = CascadeType.PERSIST)
    private List<WishlistItem> items = new ArrayList<>();

    public List<WishlistItem> getItems() {
        return items;
    }
}
```

```json expect
{
  "claims": [
    { "kind": "intent.deletes", "element": "remove-wishlist-item-deletes-item", "outcome": "contradicted" }
  ],
  "findings": [
    { "rule": "claim/intent.deletes", "severity": "error", "subject": "remove-wishlist-item-deletes-item" }
  ]
}
```

## generic-repository-loop

`DeleteAd` deletes an `Ad` and its `AdMember`s through a generic repository whose `Delete` takes any entity. Nothing types what each call deletes, so each is read from where its value comes from: `ad` is loaded with `Find<Ad>`, and `member` is each item of the `Find<AdMember>` list the loop runs over.

```json case
{ "phase": 4, "kinds": ["intent.deletes"], "requirements": ["R2"], "packs": ["intent.core", "intent.domain", "intent.services", "intent.efcore"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Ads.Domain",
        "elements": [
          { "id": "ad", "type": "Class", "name": "Ad",
            "children": [
              { "id": "ad-id", "type": "Attribute", "name": "Id", "typeRef": { "type": "guid" }, "stereotypes": { "Primary Key": {} } }
            ] },
          { "id": "ad-member", "type": "Class", "name": "AdMember",
            "children": [
              { "id": "ad-member-id", "type": "Attribute", "name": "Id", "typeRef": { "type": "guid" }, "stereotypes": { "Primary Key": {} } },
              { "id": "ad-member-ad-id", "type": "Attribute", "name": "AdId", "typeRef": { "type": "guid" } }
            ] }
        ]
      }]
    },
    "Services": {
      "packages": [{
        "id": "services", "name": "Ads.Services",
        "elements": [
          { "id": "ads-service", "type": "Service", "name": "AdsService",
            "children": [
              { "id": "delete-ad", "type": "Operation", "name": "DeleteAd", "typeRef": { "type": "guid" },
                "children": [
                  { "id": "delete-ad-id", "type": "Parameter", "name": "id", "typeRef": { "type": "guid" } }
                ] }
            ] }
        ]
      }],
      "associations": [
        { "id": "delete-ad-deletes-ad", "type": "Delete Entity Action",
          "source": { "element": "delete-ad" }, "target": { "element": "ad" } },
        { "id": "delete-ad-deletes-members", "type": "Delete Entity Action",
          "source": { "element": "delete-ad" }, "target": { "element": "ad-member", "multiplicity": "*" } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Ads", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```csharp file src/Ads/Domain/Ad.cs
namespace Ads.Domain;

public class Ad
{
    public Guid Id { get; set; }
}
```

```csharp file src/Ads/Domain/AdMember.cs
namespace Ads.Domain;

public class AdMember
{
    public Guid Id { get; set; }

    public Guid AdId { get; set; }
}
```

```csharp file src/Ads/Data/IGenericRepository.cs
using System.Linq.Expressions;

namespace Ads.Data;

public interface IGenericRepository
{
    IQueryable<T> Find<T>(Expression<Func<T, bool>> predicate) where T : class;

    void Delete<T>(T entity) where T : class;

    void Save();
}
```

```csharp file src/Ads/Services/AdsService.cs
using Ads.Data;
using Ads.Domain;

namespace Ads.Services;

public class AdsService(IGenericRepository repo)
{
    public Guid DeleteAd(Guid id)
    {
        var ad = repo.Find<Ad>(x => x.Id == id).FirstOrDefault();
        if (ad != null)
        {
            var members = repo.Find<AdMember>(x => x.AdId == id).ToList();
            foreach (var member in members)
            {
                repo.Delete(member);
            }

            repo.Delete(ad);
            repo.Save();
        }

        return id;
    }
}
```

```json expect
{
  "claims": [
    { "kind": "intent.deletes", "element": "delete-ad-deletes-ad", "outcome": "verified", "expected": "present", "actual": "present",
      "at": "src/Ads/Services/AdsService.cs:19" },
    { "kind": "intent.deletes", "element": "delete-ad-deletes-members", "outcome": "verified", "expected": "present", "actual": "present",
      "at": "src/Ads/Services/AdsService.cs:16" }
  ]
}
```

## generic-repository-loop-parent-not-deleted

The `Ad` itself is no longer deleted, only its members. The loop's deletes are of `AdMember`s, so they don't stand in for the `Ad`'s: one claim is contradicted, the other still verified.

```json case
{ "phase": 4, "base": "generic-repository-loop", "kinds": ["intent.deletes"], "requirements": ["R8"], "packs": ["intent.core", "intent.domain", "intent.services", "intent.efcore"], "language": "csharp" }
```

```csharp file src/Ads/Services/AdsService.cs
using Ads.Data;
using Ads.Domain;

namespace Ads.Services;

public class AdsService(IGenericRepository repo)
{
    public Guid DeleteAd(Guid id)
    {
        var ad = repo.Find<Ad>(x => x.Id == id).FirstOrDefault();
        if (ad != null)
        {
            var members = repo.Find<AdMember>(x => x.AdId == id).ToList();
            foreach (var member in members)
            {
                repo.Delete(member);
            }

            repo.Save();
        }

        return id;
    }
}
```

```json expect
{
  "claims": [
    { "kind": "intent.deletes", "element": "delete-ad-deletes-ad", "outcome": "contradicted", "expected": "present", "actual": "absent" },
    { "kind": "intent.deletes", "element": "delete-ad-deletes-members", "outcome": "verified", "expected": "present", "actual": "present",
      "at": "src/Ads/Services/AdsService.cs:16" }
  ],
  "findings": [
    { "rule": "claim/intent.deletes", "severity": "error", "subject": "delete-ad-deletes-ad", "messageContains": "no delete or remove of `Ad` is made" }
  ]
}
```

## modelled-repository-interface

The Domain designer's `AccountRepository` is `Account`'s repository, and the code gives it an interface of its own, `IAccountRepository`, with no generic base naming the entity. The use case deletes through that interface, given only the account's id: `_accountRepository.Delete(account.Id)`. The model says whose repository it is, so the call deletes an `Account`, whatever the repository runs inside (here raw SQL, which states no entity of its own). `Credit` has no repository, and nothing deletes one.

```json case
{ "phase": 4, "kinds": ["intent.deletes"], "requirements": ["R2", "R33"], "packs": ["intent.core", "intent.domain", "intent.services", "intent.interactions"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Bank.Domain",
        "elements": [
          { "id": "account", "type": "Class", "name": "Account",
            "children": [
              { "id": "account-id", "type": "Attribute", "name": "Id", "typeRef": { "type": "guid" } }
            ] },
          { "id": "credit", "type": "Class", "name": "Credit" },
          { "id": "account-repository", "type": "Repository", "name": "AccountRepository", "typeRef": { "element": "account" },
            "children": [
              { "id": "account-repository-delete", "type": "Operation", "name": "Delete",
                "children": [
                  { "id": "account-repository-delete-id", "type": "Parameter", "name": "id", "typeRef": { "type": "guid" } }
                ] }
            ] }
        ]
      }]
    },
    "Services": {
      "packages": [{
        "id": "services", "name": "Bank.Application",
        "elements": [
          { "id": "close-account", "type": "Service", "name": "CloseAccountUseCase",
            "children": [
              { "id": "close-account-execute", "type": "Operation", "name": "Execute",
                "children": [
                  { "id": "close-account-execute-account", "type": "Parameter", "name": "account", "typeRef": { "element": "account" } }
                ] }
            ] }
        ]
      }],
      "associations": [
        { "id": "close-deletes-account", "type": "Delete Entity Action", "source": { "element": "close-account-execute" }, "target": { "element": "account" } },
        { "id": "close-deletes-credit", "type": "Delete Entity Action", "source": { "element": "close-account-execute" }, "target": { "element": "credit" } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Bank", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```csharp file src/Domain/Account.cs
namespace Bank.Domain;

public class Account
{
    public Guid Id { get; private set; }
}

public class Credit
{
}

public interface IAccountRepository
{
    Task Delete(Guid id);
}
```

```csharp file src/Infrastructure/AccountRepository.cs
using Bank.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bank.Infrastructure;

public sealed class AccountRepository : IAccountRepository
{
    private readonly DbContext _context;

    public AccountRepository(DbContext context) => _context = context;

    public async Task Delete(Guid id) =>
        await _context.Database.ExecuteSqlRawAsync("DELETE FROM Account WHERE Id = {0}", id);
}
```

```csharp file src/Application/CloseAccountUseCase.cs
using Bank.Domain;

namespace Bank.Application;

public sealed class CloseAccountUseCase
{
    private readonly IAccountRepository _accountRepository;

    public CloseAccountUseCase(IAccountRepository accountRepository) => _accountRepository = accountRepository;

    public async Task Execute(Account account)
    {
        await _accountRepository.Delete(account.Id);
    }
}
```

```json expect
{
  "claims": [
    { "kind": "intent.deletes", "element": "close-deletes-account", "outcome": "verified", "expected": "present", "actual": "present",
      "at": "src/Application/CloseAccountUseCase.cs:13" },
    { "kind": "intent.deletes", "element": "close-deletes-credit", "outcome": "contradicted", "expected": "present", "actual": "absent" }
  ],
  "findings": [
    { "rule": "claim/intent.deletes", "severity": "error", "subject": "close-deletes-credit" }
  ]
}
```

## ef-owned-item-removed-null-forgiving

`DeleteAddressCommand` deletes an `Address` by removing it from its `Customer`'s addresses, which EF Core deletes as an owned item (`OwnsMany`). The code writes `customer.Addresses!.Remove(address)`: the `!` only quiets a nullable warning, so the removal is made on the `Addresses` property, a collection of `Address`.

```json case
{ "phase": 4, "kinds": ["intent.deletes"], "requirements": ["R2", "R33"], "packs": ["intent.core", "intent.domain", "intent.services", "intent.mediatr", "intent.efcore"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Ordering.Domain",
        "elements": [
          { "id": "customer", "type": "Class", "name": "Customer",
            "children": [
              { "id": "customer-id", "type": "Attribute", "name": "Id", "typeRef": { "type": "guid" }, "stereotypes": { "Primary Key": {} } }
            ] },
          { "id": "address", "type": "Class", "name": "Address",
            "children": [
              { "id": "address-id", "type": "Attribute", "name": "Id", "typeRef": { "type": "guid" }, "stereotypes": { "Primary Key": {} } },
              { "id": "address-line1", "type": "Attribute", "name": "Line1", "typeRef": { "type": "string" } }
            ] }
        ]
      }],
      "associations": [
        { "id": "customer-addresses", "type": "Association",
          "source": { "element": "customer", "name": "Customer", "multiplicity": "1", "navigable": false },
          "target": { "element": "address", "name": "Addresses", "multiplicity": "*", "navigable": true } }
      ]
    },
    "Services": {
      "packages": [{
        "id": "services", "name": "Ordering.Application",
        "elements": [
          { "id": "delete-address", "type": "Command", "name": "DeleteAddressCommand",
            "children": [
              { "id": "delete-address-customer-id", "type": "DTO-Field", "name": "CustomerId", "typeRef": { "type": "guid" } },
              { "id": "delete-address-address-id", "type": "DTO-Field", "name": "AddressId", "typeRef": { "type": "guid" } }
            ] }
        ]
      }],
      "associations": [
        { "id": "delete-address-deletes-address", "type": "Delete Entity Action",
          "source": { "element": "delete-address" }, "target": { "element": "address" } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Ordering", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```csharp file src/Ordering.Domain/Customer.cs
namespace Ordering.Domain;

public class Customer
{
    public Guid Id { get; set; }

    public virtual ICollection<Address>? Addresses { get; set; } = [];
}
```

```csharp file src/Ordering.Domain/Address.cs
namespace Ordering.Domain;

public class Address
{
    public Guid Id { get; set; }

    public string Line1 { get; set; } = "";
}
```

```csharp file src/Ordering.Infrastructure/OrderingContext.cs
using Microsoft.EntityFrameworkCore;
using Ordering.Domain;

namespace Ordering.Infrastructure;

public class OrderingContext(DbContextOptions<OrderingContext> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Customer>(builder => builder.OwnsMany(c => c.Addresses, a => a.WithOwner()));
    }
}
```

```csharp file src/Ordering.Domain/IEFRepository.cs
namespace Ordering.Domain;

public interface IEFRepository<TDomain, TPersistence>
{
    void Add(TDomain entity);

    void Remove(TDomain entity);
}
```

```csharp file src/Ordering.Domain/ICustomerRepository.cs
namespace Ordering.Domain;

public interface ICustomerRepository : IEFRepository<Customer, Customer>
{
    Task<Customer?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default);
}
```

```csharp file src/Ordering.Application/Customers/DeleteAddressCommand.cs
namespace Ordering.Application.Customers;

public record DeleteAddressCommand(Guid CustomerId, Guid AddressId) : IRequest;
```

```csharp file src/Ordering.Application/Customers/DeleteAddressCommandHandler.cs
using Ordering.Domain;

namespace Ordering.Application.Customers;

public class DeleteAddressCommandHandler(ICustomerRepository customerRepository) : IRequestHandler<DeleteAddressCommand>
{
    public async Task Handle(DeleteAddressCommand request, CancellationToken cancellationToken)
    {
        var customer = await customerRepository.FindByIdAsync(request.CustomerId, cancellationToken);
        var address = customer?.Addresses?.SingleOrDefault(a => a.Id == request.AddressId);
        if (customer is null || address is null)
        {
            throw new InvalidOperationException($"Address '{request.AddressId}' was not found.");
        }

        customer.Addresses!.Remove(address);
    }
}
```

```json expect
{
  "claims": [
    { "kind": "intent.deletes", "element": "delete-address-deletes-address", "outcome": "verified", "expected": "present", "actual": "present",
      "at": "src/Ordering.Application/Customers/DeleteAddressCommandHandler.cs:16" }
  ]
}
```

## ef-orphan-of-a-required-relationship

EF Core deletes a dependent removed from a loaded principal's navigation when the relationship requires it, and only clears its foreign key when it is optional (user, 2026-12-11: each persistence framework's own rules). An `OrderLine`'s `OrderId` can't be null, so `RemoveLineCommand` deletes the line; a `Tag`'s `OrderId` can, so `RemoveTagCommand` leaves the tag, and its Delete Entity Action isn't in the code. No association is modelled, so the code alone decides.

```json case
{ "phase": 4, "kinds": ["intent.deletes"], "requirements": ["R2", "R8", "R33"], "packs": ["intent.core", "intent.domain", "intent.services", "intent.mediatr", "intent.efcore"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Shop.Domain",
        "elements": [
          { "id": "order", "type": "Class", "name": "Order" },
          { "id": "order-line", "type": "Class", "name": "OrderLine" },
          { "id": "tag", "type": "Class", "name": "Tag" }
        ]
      }]
    },
    "Services": {
      "packages": [{
        "id": "services", "name": "Shop.Application",
        "elements": [
          { "id": "remove-line", "type": "Command", "name": "RemoveLineCommand" },
          { "id": "remove-tag", "type": "Command", "name": "RemoveTagCommand" }
        ]
      }],
      "associations": [
        { "id": "remove-line-deletes-line", "type": "Delete Entity Action", "source": { "element": "remove-line" }, "target": { "element": "order-line" } },
        { "id": "remove-tag-deletes-tag", "type": "Delete Entity Action", "source": { "element": "remove-tag" }, "target": { "element": "tag" } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Shop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```csharp file src/Domain/Order.cs
namespace Shop.Domain;

public class Order
{
    public Guid Id { get; set; }

    public List<OrderLine> Lines { get; } = [];

    public List<Tag> Tags { get; } = [];
}

public class OrderLine
{
    public Guid Id { get; set; }

    public Guid OrderId { get; set; }
}

public class Tag
{
    public Guid Id { get; set; }

    public Guid? OrderId { get; set; }
}
```

```csharp file src/Infrastructure/ShopContext.cs
using Microsoft.EntityFrameworkCore;
using Shop.Domain;

namespace Shop.Infrastructure;

public class ShopContext(DbContextOptions<ShopContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();
}
```

```csharp file src/Application/Commands.cs
using MediatR;
using Shop.Domain;
using Shop.Infrastructure;

namespace Shop.Application;

public record RemoveLineCommand(Guid OrderId, Guid LineId) : IRequest;

public record RemoveTagCommand(Guid OrderId, Guid TagId) : IRequest;

public class RemoveLineCommandHandler(ShopContext db) : IRequestHandler<RemoveLineCommand>
{
    public async Task Handle(RemoveLineCommand request, CancellationToken cancellationToken)
    {
        Order order = await db.Orders.Include(x => x.Lines).SingleAsync(x => x.Id == request.OrderId, cancellationToken);
        OrderLine line = order.Lines.Single(x => x.Id == request.LineId);
        order.Lines.Remove(line);
        await db.SaveChangesAsync(cancellationToken);
    }
}

public class RemoveTagCommandHandler(ShopContext db) : IRequestHandler<RemoveTagCommand>
{
    public async Task Handle(RemoveTagCommand request, CancellationToken cancellationToken)
    {
        Order order = await db.Orders.Include(x => x.Tags).SingleAsync(x => x.Id == request.OrderId, cancellationToken);
        Tag tag = order.Tags.Single(x => x.Id == request.TagId);
        order.Tags.Remove(tag);
        await db.SaveChangesAsync(cancellationToken);
    }
}
```

```json expect
{
  "claims": [
    { "kind": "intent.deletes", "element": "remove-line-deletes-line", "outcome": "verified", "at": "src/Application/Commands.cs:17" },
    { "kind": "intent.deletes", "element": "remove-tag-deletes-tag", "outcome": "contradicted" }
  ],
  "findings": [
    { "rule": "claim/intent.deletes", "severity": "error", "subject": "remove-tag-deletes-tag" },
    { "rule": "claim/intent.deletes", "count": 1 }
  ]
}
```
