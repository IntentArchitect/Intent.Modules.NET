# page.route

A page's routes: the Page stereotype's Route in the User Interface designer, or the Route stereotype's Path in the Java spike's Front End designer. The kind is a set compared with `subset`, its items compared as routes (`itemComparer: route`): the model's route must be among the routes the code serves for the page, and further routes the code serves aren't drift (principle 1; claim-catalog.md, Notes on kinds). The `route` item comparer ignores a leading or trailing `/`, case in literal segments, and parameter constraints. The kind is `stated: whenSet`, so a modelled route the code doesn't state is contradicted, never taken from a convention (decision 4).

The Blazor cases use the `intent.ui` pack and the Blazor reader. A Blazor page states its routes with one `@page` directive each, and each is one item of its component's set. The `mvc-*` cases read ASP.NET Core MVC views with the MVC reader (`intent.mvc`): a view's routes are the URLs of the actions that take a GET and render it, as ASP.NET Core's conventional and attribute routing serve them, and a Razor Page's are its path under `Pages` with its `@page` template. The Vue cases use the Java spike's own Front End designer, which no stock pack knows: its house pack extends `intent.ui`, claiming the stock kinds on its own elements with the stock bindings (where a page is, its route), and the stock Vue reader (`intent.vue`) reads the page's record in `router.ts`. A route written `/products/:id`, as vue-router and the Front End designer write it, is `/products/{id}`.

## verified-constraint

The model's route `/item/{itemId}` and the code's `@page "/item/{itemId:int}"` differ only by the leading `/` and the parameter's constraint, which the `route` item comparer ignores.

```json case
{ "phase": 6, "kinds": ["page.route"], "traces": ["ESC-FE-12"], "requirements": ["R2", "R10", "R38"], "packs": ["intent.core", "intent.ui"], "language": "csharp" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "webapp", "name": "WebApp",
        "elements": [
          { "id": "pages", "type": "Folder", "name": "Pages",
            "children": [
              { "id": "item-page", "type": "Component", "name": "ItemPage",
                "stereotypes": { "Page": { "Route": "/item/{itemId}" } } }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "eShop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```razor file src/WebApp/Components/Pages/Item/ItemPage.razor
@page "/item/{itemId:int}"
@inject CatalogService CatalogService

<PageTitle>@item?.Name | AdventureWorks</PageTitle>

@code {
    private CatalogItem? item;

    [Parameter]
    public int ItemId { get; set; }

    protected override async Task OnInitializedAsync()
    {
        item = await CatalogService.GetCatalogItem(ItemId);
    }
}
```

```json expect
{
  "claims": [
    { "kind": "page.route", "element": "item-page", "outcome": "verified",
      "expected": "item/{itemId}", "at": "src/WebApp/Components/Pages/Item/ItemPage.razor:1" }
  ]
}
```

## verified-extra-route

The Cart page answers on `/cart` and on the older `/basket`, one `@page` each. The model names only `/cart`, which is among the code's routes, so the claim is verified: the code's set is `basket, cart`, sorted, and the route the model doesn't mention isn't drift.

```json case
{ "phase": 6, "base": "verified-constraint", "without": ["src/WebApp/Components/Pages/Item/ItemPage.razor"], "kinds": ["page.route"], "cases": ["engine/comparers"], "traces": ["ESC-FE-12"], "requirements": ["R1", "R10"], "packs": ["intent.core", "intent.ui"], "language": "csharp" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "webapp", "name": "WebApp",
        "elements": [
          { "id": "pages", "type": "Folder", "name": "Pages",
            "children": [
              { "id": "cart-page", "type": "Component", "name": "CartPage",
                "stereotypes": { "Page": { "Route": "/cart" } } }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "eShop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```razor file src/WebApp/Components/Pages/Cart/CartPage.razor
@page "/cart"
@page "/basket"
@inject BasketState Basket

<PageTitle>Shopping Bag | AdventureWorks</PageTitle>
```

```json expect
{
  "claims": [
    { "kind": "page.route", "element": "cart-page", "outcome": "verified", "expected": "cart", "actual": "basket, cart" }
  ],
  "findings": [
    { "rule": "claim/page.route", "subject": "cart-page", "count": 0 }
  ]
}
```

## contradicted

eShopCustom's `page.route`: the model says the Cart page is at `/bag`, and its `@page` directives say `/cart` and `/basket`. The model's route is in neither, so the claim is contradicted, and the finding names the routes the code does serve.

```json case
{ "phase": 6, "base": "verified-extra-route", "kinds": ["page.route"], "traces": ["ESC-FE-12"], "requirements": ["R2", "R11", "R14"], "packs": ["intent.core", "intent.ui"], "language": "csharp" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "webapp", "name": "WebApp",
        "elements": [
          { "id": "pages", "type": "Folder", "name": "Pages",
            "children": [
              { "id": "cart-page", "type": "Component", "name": "CartPage",
                "stereotypes": { "Page": { "Route": "/bag" } } }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "eShop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```json expect
{
  "claims": [
    { "kind": "page.route", "element": "cart-page", "outcome": "contradicted", "expected": "bag", "actual": "basket, cart" }
  ],
  "findings": [
    { "rule": "claim/page.route", "severity": "error", "subject": "cart-page", "messageContains": "cart" }
  ]
}
```

## contradicted-not-stated

The model gives the Cart page the route `/cart`, and its file has no `@page`. The route is `whenSet`, the page's component is in the code, and no `@page` row reaches its claim, so the claim is contradicted with the code side "not stated" (R4). Nothing derives a route from the file's name or folder, and the query has no `absent`, which a `whenSet` kind refuses.

```json case
{ "phase": 6, "base": "verified-extra-route", "kinds": ["page.route"], "traces": ["ESC-FE-12"], "requirements": ["R4"], "packs": ["intent.core", "intent.ui"], "language": "csharp" }
```

```razor file src/WebApp/Components/Pages/Cart/CartPage.razor
@inject BasketState Basket

<PageTitle>Shopping Bag | AdventureWorks</PageTitle>
```

```json expect
{
  "claims": [
    { "kind": "page.route", "element": "cart-page", "outcome": "contradicted", "expected": "cart", "actual": null }
  ],
  "findings": [
    { "rule": "claim/page.route", "severity": "error", "subject": "cart-page", "messageContains": "doesn't state" }
  ]
}
```

## java-verified

The Java spike's Vue storefront registers its pages in `router.ts`, one `{ path, component }` record each. The stock Vue reader reads the `path` of the record whose component is the page its `type.exists` claim located, a set of one route; the vocabulary splits the model's Path into a set the same way.

```json case
{ "phase": 6, "kinds": ["page.route"], "traces": ["JAV-FE-04"], "requirements": ["R2", "R28", "R38"], "packs": ["intent.core", "intent.ui", "house.shop"], "language": "typescript" }
```

```json pack
{
  "id": "house.shop",
  "version": "1.0.0",
  "engine": "^1.0.0",
  "requires": [{ "id": "intent.ui", "version": "^1.0.0" }],
  "languages": ["typescript"],
  "designers": ["Front End"],
  "vocabulary": {
    "Front End": {
      "entries": [
        {
          "kind": "type.exists",
          "for": { "element": "Page" },
          "value": "self",
          "bindings": { "Name": "name", "Component": "name", "Path": "stereotype('Implementation').Path" },
          "own": ["Name"],
          "source": "the page's Implementation Path"
        },
        {
          "kind": "page.route",
          "for": { "element": "Page" },
          "value": "split(stereotype('Route').Path, ',')",
          "bindings": { "Page": "name" },
          "own": ["Page"],
          "dependsOn": "type.exists",
          "source": "the Route stereotype's Path"
        }
      ]
    }
  }
}
```

```json model
{
  "designers": {
    "Front End": {
      "packages": [{
        "id": "storefront", "name": "Storefront",
        "elements": [
          { "id": "product-details-page", "type": "Page", "name": "ProductDetailsPage",
            "stereotypes": {
              "Route": { "Path": "/products/:id" },
              "Implementation": { "Path": "src/pages/ProductDetailsPage.vue" }
            } }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "shop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```typescript file src/router.ts
import { createRouter, createWebHistory } from 'vue-router';
import CatalogPage from './pages/CatalogPage.vue';
import ProductDetailsPage from './pages/ProductDetailsPage.vue';

export const router = createRouter({
    history: createWebHistory(),
    routes: [
        { path: '/', component: CatalogPage },
        { path: '/products/:id', component: ProductDetailsPage },
    ],
});
```

```vue file src/pages/CatalogPage.vue
<template>
    <h1>Catalog</h1>
</template>
```

```vue file src/pages/ProductDetailsPage.vue
<script setup lang="ts">
import { useRoute } from 'vue-router';

const route = useRoute();
</script>

<template>
    <h1>{{ route.params.id }}</h1>
</template>
```

```json expect
{
  "claims": [
    { "kind": "type.exists", "element": "product-details-page", "outcome": "verified", "at": "src/pages/ProductDetailsPage.vue:2" },
    { "kind": "page.route", "element": "product-details-page", "outcome": "verified", "actual": "products/{id}", "at": "src/router.ts:9" }
  ]
}
```

## java-contradicted

The model's Route Path says `/product/:id`, and the router mounts the page at `/products/:id`.

```json case
{ "phase": 6, "base": "java-verified", "kinds": ["page.route"], "traces": ["JAV-FE-04"], "requirements": ["R2", "R14"], "packs": ["intent.core", "intent.ui", "house.shop"], "language": "typescript" }
```


```json model
{
  "designers": {
    "Front End": {
      "packages": [{
        "id": "storefront", "name": "Storefront",
        "elements": [
          { "id": "product-details-page", "type": "Page", "name": "ProductDetailsPage",
            "stereotypes": {
              "Route": { "Path": "/product/:id" },
              "Implementation": { "Path": "src/pages/ProductDetailsPage.vue" }
            } }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "shop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```json expect
{
  "claims": [
    { "kind": "page.route", "element": "product-details-page", "outcome": "contradicted", "at": "src/router.ts:9" }
  ],
  "findings": [
    { "rule": "claim/page.route", "severity": "error", "subject": "product-details-page" }
  ]
}
```

## vue-standard-page

The standard User Interface designer (2.0.0): a Page element's Page stereotype gives its Route in the model's syntax, `/products/{id}`. The stock Vue reader reads the route record that mounts the page, `/products/:id`, as `products/{id}`, so the two match.

```json case
{ "phase": 6, "kinds": ["page.route"], "requirements": ["R2", "R10", "R38"], "packs": ["intent.core", "intent.ui"], "language": "typescript" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "storefront", "name": "Storefront", "type": "User Interface Package",
        "elements": [
          { "id": "pages", "type": "Folder", "name": "pages", "children": [
            { "id": "product-details-page", "type": "Page", "name": "ProductDetailsPage", "stereotypes": { "Page": { "Route": "/products/{id}" } } },
            { "id": "cart-page", "type": "Page", "name": "CartPage", "stereotypes": { "Page": { "Route": "/basket" } } }
          ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "shop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```typescript file src/router.ts
import type { RouteRecordRaw } from 'vue-router';
import ProductDetailsPage from './pages/ProductDetailsPage.vue';
import CartPage from './pages/CartPage.vue';

export const routes: RouteRecordRaw[] = [
    { path: '/products/:id', component: ProductDetailsPage },
    { path: '/cart', component: CartPage },
];
```

```vue file src/pages/ProductDetailsPage.vue
<script setup lang="ts">
const title = 'Product';
</script>
```

```vue file src/pages/CartPage.vue
<script setup lang="ts">
const title = 'Cart';
</script>
```

```json expect
{
  "claims": [
    { "kind": "page.route", "element": "product-details-page", "outcome": "verified", "expected": "products/{id}", "actual": "products/{id}", "at": "src/router.ts:6" },
    { "kind": "page.route", "element": "cart-page", "outcome": "contradicted", "expected": "basket", "actual": "cart", "at": "src/router.ts:7" }
  ],
  "findings": [
    { "rule": "claim/page.route", "severity": "error", "subject": "cart-page" }
  ]
}
```

## vue-lazy-route-through-path-alias

A route record's lazy `component: () => import('@/pages/AboutPage.vue')` loads its page through the `@/*` alias `tsconfig.json`'s `paths` declare, which the lazy import resolves as an `import` statement does. So `AboutPage` is the page at `/about`, and the model's `/info` is contradicted.

```json case
{ "phase": "later", "kinds": ["page.route"], "requirements": ["R2", "R10", "R38"], "packs": ["intent.core", "intent.ui"], "language": "typescript" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "storefront", "name": "Storefront", "type": "User Interface Package",
        "elements": [
          { "id": "pages", "type": "Folder", "name": "pages", "children": [
            { "id": "home-page", "type": "Page", "name": "HomePage", "stereotypes": { "Page": { "Route": "/" } } },
            { "id": "about-page", "type": "Page", "name": "AboutPage", "stereotypes": { "Page": { "Route": "/info" } } }
          ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "shop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```json file tsconfig.json
{
  "compilerOptions": {
    "baseUrl": ".",
    "paths": { "@/*": ["src/*"] }
  }
}
```

```typescript file src/router.ts
import type { RouteRecordRaw } from 'vue-router';

export const routes: RouteRecordRaw[] = [
    { path: '/', component: () => import('@/pages/HomePage.vue') },
    { path: '/about', component: () => import('@/pages/AboutPage.vue') },
];
```

```vue file src/pages/HomePage.vue
<script setup lang="ts">
const title = 'Home';
</script>
```

```vue file src/pages/AboutPage.vue
<script setup lang="ts">
const title = 'About';
</script>
```

```json expect
{
  "claims": [
    { "kind": "page.route", "element": "home-page", "outcome": "verified", "at": "src/router.ts:4" },
    { "kind": "page.route", "element": "about-page", "outcome": "contradicted", "expected": "info", "actual": "about", "at": "src/router.ts:5" }
  ],
  "findings": [
    { "rule": "claim/page.route", "severity": "error", "subject": "about-page" }
  ]
}
```

## angular-lazy-routes-through-path-aliases

Angular's lazy routes loaded through the path aliases `tsconfig.json` declares: `loadComponent: () => import('@features/dashboard/dashboard')` loads the `Dashboard` page, and `loadChildren: () => import('@features/users/users.routes')` loads a routes file whose routes are joined under `users`, with the loading route's guard. Each lazy import resolves through the aliases as an `import` statement does. So `UserDetail` is at `/users/{id}`, and the model's `/user/{id}` is contradicted.

```json case
{ "phase": "later", "kinds": ["page.route", "component.kind"], "requirements": ["R2", "R10", "R38"], "packs": ["intent.core", "intent.ui"], "language": "typescript" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "app", "name": "App", "type": "User Interface Package",
        "elements": [
          { "id": "shell", "type": "Layout", "name": "App" },
          { "id": "dashboard", "type": "Page", "name": "Dashboard", "stereotypes": { "Page": { "Route": "/dashboard" } } },
          { "id": "user-list", "type": "Page", "name": "UserList", "stereotypes": { "Page": { "Route": "/users" } } },
          { "id": "user-detail", "type": "Page", "name": "UserDetail", "stereotypes": { "Page": { "Route": "/user/{id}" } } }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "app", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```json file tsconfig.json
{
  "compilerOptions": {
    "baseUrl": "./",
    "paths": { "@features/*": ["src/features/*"], "@core/*": ["src/core/*"] }
  }
}
```

```typescript file src/main.ts
import { bootstrapApplication } from '@angular/platform-browser';
import { provideRouter } from '@angular/router';
import { App } from './app/app';
import { routes } from './app/app.routes';

bootstrapApplication(App, { providers: [provideRouter(routes)] });
```

```typescript file src/app/app.ts
import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';

@Component({ selector: 'app-root', imports: [RouterOutlet], template: `<router-outlet />` })
export class App {}
```

```typescript file src/app/app.routes.ts
import { Routes } from '@angular/router';
import { authGuard } from '@core/auth-guard';

export const routes: Routes = [
    { path: '', redirectTo: '/dashboard', pathMatch: 'full' },
    { path: 'dashboard', loadComponent: () => import('@features/dashboard/dashboard').then((m) => m.Dashboard) },
    { path: 'users', canActivate: [authGuard], loadChildren: () => import('@features/users/users.routes').then((m) => m.USER_ROUTES) },
];
```

```typescript file src/core/auth-guard.ts
import { CanActivateFn } from '@angular/router';

export const authGuard: CanActivateFn = () => true;
```

```typescript file src/features/users/users.routes.ts
import { Routes } from '@angular/router';

export const USER_ROUTES: Routes = [
    { path: '', loadComponent: () => import('./user-list').then((m) => m.UserList) },
    { path: ':id', loadComponent: () => import('@features/users/user-detail').then((m) => m.UserDetail) },
];
```

```typescript file src/features/dashboard/dashboard.ts
import { Component } from '@angular/core';

@Component({ selector: 'app-dashboard', template: `<h1>Dashboard</h1>` })
export class Dashboard {}
```

```typescript file src/features/users/user-list.ts
import { Component } from '@angular/core';

@Component({ selector: 'app-user-list', template: `<h1>Users</h1>` })
export class UserList {}
```

```typescript file src/features/users/user-detail.ts
import { Component } from '@angular/core';

@Component({ selector: 'app-user-detail', template: `<h1>User</h1>` })
export class UserDetail {}
```

```json expect
{
  "claims": [
    { "kind": "component.kind", "element": "dashboard", "outcome": "verified", "actual": "Page" },
    { "kind": "component.kind", "element": "user-list", "outcome": "verified", "actual": "Page" },
    { "kind": "component.kind", "element": "user-detail", "outcome": "verified", "actual": "Page" },
    { "kind": "page.route", "element": "dashboard", "outcome": "verified", "actual": "dashboard", "at": "src/app/app.routes.ts:6" },
    { "kind": "page.route", "element": "user-list", "outcome": "verified", "actual": "users" },
    { "kind": "page.route", "element": "user-detail", "outcome": "contradicted", "expected": "user/{id}", "actual": "users/{id}", "at": "src/features/users/users.routes.ts:5" }
  ],
  "findings": [
    { "rule": "claim/component.kind", "count": 0 },
    { "rule": "claim/page.route", "severity": "error", "subject": "user-detail" }
  ]
}
```

## react-standard-page

The standard User Interface designer (2.0.0) read against react-router's route objects by the stock React reader. A child route's path is joined to its parent's, an index route has its parent's path, and a route mounts a component through its `element` or its `Component`. `/products/:id` reads as `products/{id}`; the cart page is at `/cart`, not the modelled `/basket`.

```json case
{ "phase": 6, "kinds": ["page.route"], "requirements": ["R2", "R10", "R38"], "packs": ["intent.core", "intent.ui"], "language": "typescript" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "storefront", "name": "Storefront", "type": "User Interface Package",
        "elements": [
          { "id": "pages", "type": "Folder", "name": "pages", "children": [
            { "id": "catalog-page", "type": "Page", "name": "CatalogPage", "stereotypes": { "Page": { "Route": "/" } } },
            { "id": "product-details-page", "type": "Page", "name": "ProductDetailsPage", "stereotypes": { "Page": { "Route": "/products/{id}" } } },
            { "id": "cart-page", "type": "Page", "name": "CartPage", "stereotypes": { "Page": { "Route": "/basket" } } }
          ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "shop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```tsx file src/router.tsx
import { createBrowserRouter } from 'react-router-dom';
import Shell from './Shell';
import CatalogPage from './pages/CatalogPage';
import ProductDetailsPage from './pages/ProductDetailsPage';
import CartPage from './pages/CartPage';

export const router = createBrowserRouter([
    {
        path: '/',
        element: <Shell />,
        children: [
            { index: true, element: <CatalogPage /> },
            { path: 'products/:id', element: <ProductDetailsPage /> },
            { path: 'cart', Component: CartPage },
        ],
    },
]);
```

```tsx file src/Shell.tsx
import { Outlet } from 'react-router-dom';

export default function Shell() {
    return <main><Outlet /></main>;
}
```

```tsx file src/pages/CatalogPage.tsx
export default function CatalogPage() {
    return <h1>Catalog</h1>;
}
```

```tsx file src/pages/ProductDetailsPage.tsx
export default function ProductDetailsPage() {
    return <h1>Product</h1>;
}
```

```tsx file src/pages/CartPage.tsx
export default function CartPage() {
    return <h1>Cart</h1>;
}
```

```json expect
{
  "claims": [
    { "kind": "page.route", "element": "catalog-page", "outcome": "verified", "at": "src/router.tsx:12" },
    { "kind": "page.route", "element": "product-details-page", "outcome": "verified", "expected": "products/{id}", "actual": "products/{id}", "at": "src/router.tsx:13" },
    { "kind": "page.route", "element": "cart-page", "outcome": "contradicted", "expected": "basket", "actual": "cart", "at": "src/router.tsx:14" }
  ],
  "findings": [
    { "rule": "claim/page.route", "severity": "error", "subject": "cart-page" }
  ]
}
```

## react-jsx-routes

The same routes written as `<Route>` elements in a JavaScript front end. A pathless layout route nests the others, a route's `element` can wrap its page in a guard (`<RequireAuth><OrderPage /></RequireAuth>` mounts `OrderPage`), and a page can be lazily imported with `lazy(() => import(...))`. The shell hosts an `<Outlet />`, so it is the layout.

```json case
{ "phase": 6, "kinds": ["page.route", "component.kind"], "requirements": ["R2", "R10", "R38"], "packs": ["intent.core", "intent.ui"], "language": "typescript" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "storefront", "name": "Storefront", "type": "User Interface Package",
        "elements": [
          { "id": "shell", "type": "Layout", "name": "Shell" },
          { "id": "home-page", "type": "Page", "name": "HomePage", "stereotypes": { "Page": { "Route": "/" } } },
          { "id": "order-page", "type": "Page", "name": "OrderPage", "stereotypes": { "Page": { "Route": "/orders/{id}" } } },
          { "id": "reports-page", "type": "Page", "name": "ReportsPage", "stereotypes": { "Page": { "Route": "/admin/reports" } } }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "shop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```jsx file src/App.jsx
import { lazy } from 'react';
import { Route, Routes } from 'react-router-dom';
import Shell from './Shell';
import HomePage from './HomePage';
import OrderPage from './OrderPage';
import RequireAuth from './RequireAuth';

const Reports = lazy(() => import('./ReportsPage'));

export default function App() {
    return (
        <Routes>
            <Route element={<Shell />}>
                <Route index element={<HomePage />} />
                <Route path="orders/:id" element={<RequireAuth><OrderPage /></RequireAuth>} />
                <Route path="admin">
                    <Route path="reports" element={<Reports />} />
                </Route>
            </Route>
        </Routes>
    );
}
```

```jsx file src/Shell.jsx
import { Outlet } from 'react-router-dom';

export default function Shell() {
    return <div className="shell"><Outlet /></div>;
}
```

```jsx file src/HomePage.jsx
export default function HomePage() {
    return <h1>Home</h1>;
}
```

```jsx file src/OrderPage.jsx
export default function OrderPage() {
    return <h1>Order</h1>;
}
```

```jsx file src/ReportsPage.jsx
export default function ReportsPage() {
    return <h1>Reports</h1>;
}
```

```jsx file src/RequireAuth.jsx
import { Navigate } from 'react-router-dom';

export default function RequireAuth({ children }) {
    return localStorage.getItem('token') ? children : <Navigate to="/login" />;
}
```

```json expect
{
  "claims": [
    { "kind": "component.kind", "element": "shell", "outcome": "verified", "actual": "Layout", "at": "src/Shell.jsx:4" },
    { "kind": "component.kind", "element": "home-page", "outcome": "verified", "actual": "Page", "at": "src/App.jsx:14" },
    { "kind": "page.route", "element": "home-page", "outcome": "verified", "at": "src/App.jsx:14" },
    { "kind": "page.route", "element": "order-page", "outcome": "verified", "actual": "orders/{id}", "at": "src/App.jsx:15" },
    { "kind": "page.route", "element": "reports-page", "outcome": "verified", "actual": "admin/reports", "at": "src/App.jsx:17" }
  ]
}
```

## react-computed-route

A route's path read through a constant (`ROUTES.cart`) is the string the constant holds; one the code computes from what only runs in the browser can't be read, so that page's route can't be verified rather than contradicted as missing.

```json case
{ "phase": 6, "kinds": ["page.route"], "requirements": ["R2", "R10", "R38"], "packs": ["intent.core", "intent.ui"], "language": "typescript" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "storefront", "name": "Storefront", "type": "User Interface Package",
        "elements": [
          { "id": "cart-page", "type": "Page", "name": "CartPage", "stereotypes": { "Page": { "Route": "/cart" } } },
          { "id": "promo-page", "type": "Page", "name": "PromoPage", "stereotypes": { "Page": { "Route": "/promo" } } }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "shop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```tsx file src/router.tsx
import { createBrowserRouter } from 'react-router-dom';
import CartPage from './CartPage';
import PromoPage from './PromoPage';

const ROUTES = { cart: '/cart' };

export const router = createBrowserRouter([
    { path: ROUTES.cart, element: <CartPage /> },
    { path: window.location.hash.slice(1), element: <PromoPage /> },
]);
```

```tsx file src/CartPage.tsx
export default function CartPage() {
    return <h1>Cart</h1>;
}
```

```tsx file src/PromoPage.tsx
export default function PromoPage() {
    return <h1>Promo</h1>;
}
```

```json expect
{
  "claims": [
    { "kind": "page.route", "element": "cart-page", "outcome": "verified", "actual": "cart", "at": "src/router.tsx:8" },
    { "kind": "page.route", "element": "promo-page", "outcome": "cantVerify", "reason": "unreadable" }
  ],
  "findings": [
    { "rule": "claim/page.route", "subject": "cart-page", "count": 0 }
  ]
}
```

## react-file-route-no-rule

A Next.js page's route is its file's path (`app/products/[id]/page.tsx`), not code, and the React reader reads only react-router's routes. With no react-router route in the code, the page's kind and route have no rule, rather than being contradicted as a plain component with no route.

```json case
{ "phase": 6, "kinds": ["page.route", "component.kind"], "requirements": ["R2", "R38"], "packs": ["intent.core", "intent.ui"], "language": "typescript" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "storefront", "name": "Storefront", "type": "User Interface Package",
        "elements": [
          { "id": "product-page", "type": "Page", "name": "ProductPage", "stereotypes": { "Page": { "Route": "/products/{id}" } } }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "shop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```tsx file src/app/products/[id]/page.tsx
export default function ProductPage({ params }: { params: { id: string } }) {
    return <h1>Product {params.id}</h1>;
}
```

```json expect
{
  "claims": [
    { "kind": "page.route", "element": "product-page", "outcome": "cantVerify", "reason": "noRule" },
    { "kind": "component.kind", "element": "product-page", "outcome": "cantVerify", "reason": "noRule" }
  ]
}
```

## mvc-conventional-and-attribute-routes

An MVC view's routes are the URLs of the actions that take a GET and render it, as ASP.NET Core routes them. `HomeController.Index` has no route of its own, so `MapDefaultControllerRoute()`'s `{controller=Home}/{action=Index}/{id?}` serves it at `/Home/Index`, `/Home` and `/`, each default left out in turn, and the model's `/` and `/Home/Index` are among them. `OrdersController` is attribute routed: `[Route("orders")]` and `[HttpGet("{id}")]` put `Details` at `/orders/{id}`. A Razor Page is at its path under `Pages`, with its `@page` template.

```json case
{ "phase": 6, "kinds": ["page.route"], "requirements": ["R2", "R10", "R38"], "packs": ["intent.core", "intent.ui"], "language": "csharp" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "ui", "name": "Web", "type": "User Interface Package",
        "elements": [
          { "id": "home-index", "type": "Page", "name": "Index", "stereotypes": { "Page": { "Route": "/, /Home/Index" } } },
          { "id": "order-details", "type": "Page", "name": "Details", "stereotypes": { "Page": { "Route": "/orders/{id}" } } },
          { "id": "privacy", "type": "Page", "name": "Privacy", "stereotypes": { "Page": { "Route": "/Privacy" } } }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Web", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```xml file src/Web/Web.csproj
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
  </PropertyGroup>
</Project>
```

```csharp file src/Web/Program.cs
var app = WebApplication.CreateBuilder(args).Build();
app.MapDefaultControllerRoute();
app.MapRazorPages();
app.Run();
```

```csharp file src/Web/Controllers/HomeController.cs
namespace Web.Controllers;

public class HomeController : Controller
{
    public IActionResult Index() => View();
}
```

```csharp file src/Web/Controllers/OrdersController.cs
namespace Web.Controllers;

[Route("orders")]
public class OrdersController : Controller
{
    [HttpGet("{id}")]
    public IActionResult Details(int id) => View();

    [HttpPost("{id}/cancel")]
    public IActionResult Cancel(int id) => View("Details");
}
```

```cshtml file src/Web/Views/Home/Index.cshtml
<h1>Welcome</h1>
```

```cshtml file src/Web/Views/Orders/Details.cshtml
<h1>Order</h1>
```

```cshtml file src/Web/Pages/Privacy.cshtml
@page
<h1>Privacy</h1>
```

```json expect
{
  "claims": [
    { "kind": "page.route", "element": "home-index", "outcome": "verified", "at": "src/Web/Controllers/HomeController.cs:5" },
    { "kind": "page.route", "element": "order-details", "outcome": "verified", "actual": "orders/{id}", "at": "src/Web/Controllers/OrdersController.cs:7" },
    { "kind": "page.route", "element": "privacy", "outcome": "verified", "actual": "Privacy", "at": "src/Web/Pages/Privacy.cshtml:1" }
  ]
}
```

## mvc-route-not-served

A planted drift: the model puts the home page at `/Home/Welcome`, a URL no action that renders it is served at. One finding, naming the URLs the code serves it at.

```json case
{ "phase": 6, "base": "mvc-conventional-and-attribute-routes", "kinds": ["page.route"], "requirements": ["R14"], "packs": ["intent.core", "intent.ui"], "language": "csharp" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "ui", "name": "Web", "type": "User Interface Package",
        "elements": [
          { "id": "home-index", "type": "Page", "name": "Index", "stereotypes": { "Page": { "Route": "/Home/Welcome" } } },
          { "id": "order-details", "type": "Page", "name": "Details", "stereotypes": { "Page": { "Route": "/orders/{id}" } } },
          { "id": "privacy", "type": "Page", "name": "Privacy", "stereotypes": { "Page": { "Route": "/Privacy" } } }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Web", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```json expect
{
  "claims": [
    { "kind": "page.route", "element": "home-index", "outcome": "contradicted", "expected": "Home/Welcome", "actual": "Home, Home/Index" }
  ],
  "findings": [
    { "rule": "claim/page.route", "severity": "error", "subject": "home-index" }
  ],
  "noOtherFindings": true
}
```

## mvc-post-states-no-route

What only a POST renders is shown at no URL a GET reaches: `OrdersController.Details` now takes only a POST, so its view states no route, and the model's `/orders/{id}` is contradicted with the code side "not stated" (R4). The POST's route isn't read as the page's.

```json case
{ "phase": 6, "base": "mvc-conventional-and-attribute-routes", "kinds": ["page.route"], "requirements": ["R4"], "packs": ["intent.core", "intent.ui"], "language": "csharp" }
```

```csharp file src/Web/Controllers/OrdersController.cs
namespace Web.Controllers;

[Route("orders")]
public class OrdersController : Controller
{
    [HttpPost("{id}")]
    public IActionResult Details(int id) => View();
}
```

```json expect
{
  "claims": [
    { "kind": "page.route", "element": "order-details", "outcome": "contradicted", "expected": "orders/{id}", "actual": null },
    { "kind": "page.route", "element": "home-index", "outcome": "verified" }
  ],
  "findings": [
    { "rule": "claim/page.route", "severity": "error", "subject": "order-details", "messageContains": "doesn't state" }
  ],
  "noOtherFindings": true
}
```

## maui-shell-and-registered-routes

A .NET MAUI app's pages (`intent.maui`) are at each Shell content's path below the Shell (its item's, tabs' and own Routes: `/Main/Catalog`; a flyout item with no Route adds none, so the login page is at `/Login`) and at each route the code registers for them (`Routing.RegisterRoute("Basket", typeof(BasketView))`).

```json case
{ "phase": 6, "kinds": ["page.route"], "requirements": ["R2", "R38"], "packs": ["intent.core", "intent.ui"], "language": "csharp" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "ui", "name": "Shop", "type": "User Interface Package",
        "elements": [
          { "id": "login", "type": "Page", "name": "LoginView", "stereotypes": { "Page": { "Route": "/Login" } } },
          { "id": "catalog", "type": "Page", "name": "CatalogView", "stereotypes": { "Page": { "Route": "/Main/Catalog" } } },
          { "id": "basket", "type": "Page", "name": "BasketView", "stereotypes": { "Page": { "Route": "/Basket" } } }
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

```xml file src/Shop/Shop.csproj
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <UseMaui>true</UseMaui>
  </PropertyGroup>
</Project>
```

```xml file src/Shop/AppShell.xaml
<Shell x:Class="Shop.AppShell"
       xmlns="http://schemas.microsoft.com/dotnet/2021/maui"
       xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml"
       xmlns:views="clr-namespace:Shop.Views">
    <FlyoutItem>
        <ShellContent ContentTemplate="{DataTemplate views:LoginView}" Route="Login" />
    </FlyoutItem>
    <TabBar Route="Main">
        <ShellContent ContentTemplate="{DataTemplate views:CatalogView}" Route="Catalog" />
    </TabBar>
</Shell>
```

```csharp file src/Shop/AppShell.xaml.cs
using Shop.Views;

namespace Shop;

public partial class AppShell : Shell
{
    public AppShell()
    {
        Routing.RegisterRoute("Basket", typeof(BasketView));
        InitializeComponent();
    }
}
```

```csharp file src/Shop/Views/Pages.cs
namespace Shop.Views;

public class LoginView : ContentPage
{
}

public class CatalogView : ContentPage
{
}

public class BasketView : ContentPage
{
}
```

```json expect
{
  "claims": [
    { "kind": "page.route", "element": "login", "outcome": "verified", "actual": "Login", "at": "src/Shop/AppShell.xaml:6" },
    { "kind": "page.route", "element": "catalog", "outcome": "verified", "actual": "Main/Catalog", "at": "src/Shop/AppShell.xaml:9" },
    { "kind": "page.route", "element": "basket", "outcome": "verified", "actual": "Basket", "at": "src/Shop/AppShell.xaml.cs:9" }
  ],
  "others": "verified",
  "noOtherFindings": true
}
```

## maui-registered-route-changed

A planted drift: the basket is registered at `Cart`. One finding, its page route's.

```json case
{ "phase": 6, "base": "maui-shell-and-registered-routes", "kinds": ["page.route"], "requirements": ["R3"], "packs": ["intent.core", "intent.ui"], "language": "csharp" }
```

```csharp file src/Shop/AppShell.xaml.cs
using Shop.Views;

namespace Shop;

public partial class AppShell : Shell
{
    public AppShell()
    {
        Routing.RegisterRoute("Cart", typeof(BasketView));
        InitializeComponent();
    }
}
```

```json expect
{
  "claims": [
    { "kind": "page.route", "element": "basket", "outcome": "contradicted", "expected": "Basket", "actual": "Cart" }
  ],
  "findings": [
    { "rule": "claim/page.route", "severity": "error", "subject": "basket" }
  ],
  "noOtherFindings": true
}
```

## vue-file-based-routes

A Vite app routed by vue-router's file-based routing (`vue-router/vite`): its config sets the routes folder to `src/views`, and the config itself is outside the Drift Scope, read as configuration. Each page is routed by its path in that folder: `index.vue` at `/`, `products/[id].vue` at `/products/:id`. A page can give its own path: `help.vue` with `definePage({ path: '/support' })`, and `legacy.vue` with a `<route>` block's `path`. The model's `/help` is contradicted by the path `definePage` gives.

```json case
{ "phase": "later", "kinds": ["page.route"], "requirements": ["R2", "R10", "R38"], "packs": ["intent.core", "intent.ui"], "language": "typescript" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "storefront", "name": "Storefront", "type": "User Interface Package",
        "elements": [
          { "id": "views", "type": "Folder", "name": "views", "children": [
            { "id": "home-page", "type": "Page", "name": "index", "stereotypes": { "Page": { "Route": "/" } } },
            { "id": "products", "type": "Folder", "name": "products", "children": [
              { "id": "product-page", "type": "Page", "name": "[id]", "stereotypes": { "Page": { "Route": "/products/{id}" } } }
            ] },
            { "id": "help-page", "type": "Page", "name": "help", "stereotypes": { "Page": { "Route": "/help" } } },
            { "id": "legacy-page", "type": "Page", "name": "legacy", "stereotypes": { "Page": { "Route": "/old-home" } } }
          ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "shop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```typescript file vite.config.ts
import Vue from '@vitejs/plugin-vue'
import { defineConfig } from 'vite'
import VueRouter from 'vue-router/vite'

export default defineConfig({
  plugins: [
    VueRouter({ routesFolder: 'src/views' }),
    Vue(),
  ],
})
```

```vue file src/views/index.vue
<template>
  <h1>Shop</h1>
</template>
```

```vue file src/views/products/[id].vue
<script setup lang="ts">
const route = useRoute()
</script>

<template>
  <h1>{{ route.params.id }}</h1>
</template>
```

```vue file src/views/help.vue
<script setup lang="ts">
definePage({
  path: '/support',
})
</script>

<template>
  <h1>Help</h1>
</template>
```

```vue file src/views/legacy.vue
<template>
  <h1>Moved</h1>
</template>

<route lang="yaml">
path: /old-home
meta:
  layout: plain
</route>
```

```json expect
{
  "claims": [
    { "kind": "page.route", "element": "home-page", "outcome": "verified" },
    { "kind": "page.route", "element": "product-page", "outcome": "verified", "expected": "products/{id}", "actual": "products/{id}" },
    { "kind": "page.route", "element": "help-page", "outcome": "contradicted", "expected": "help", "actual": "support", "at": "src/views/help.vue:3" },
    { "kind": "page.route", "element": "legacy-page", "outcome": "verified", "expected": "old-home", "actual": "old-home", "at": "src/views/legacy.vue:6" }
  ],
  "findings": [
    { "rule": "claim/page.route", "severity": "error", "subject": "help-page" },
    { "rule": "claim/page.route", "subject": "legacy-page", "count": 0 }
  ]
}
```
