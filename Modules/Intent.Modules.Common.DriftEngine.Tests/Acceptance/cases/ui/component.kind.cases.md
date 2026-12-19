# component.kind

What a User Interface designer Component or Layout is: `Page` for a Component with the Page stereotype, `Dialog`, `Component`, or `Layout` for a Layout. The kind is `stated: always`: a component file with no `@page` and no `LayoutComponentBase` states that it is a plain component.

The `intent.ui` pack (phase 6) gives the vocabulary, and the Blazor reader reads the component: an `@page` directive makes it a page, and a `LayoutComponentBase` base a layout. The reader takes a component's files as one unit: `CartPage.razor` and `CartPage.razor.cs` are one place (R37).

The `mvc-*` cases read ASP.NET Core MVC views (`.cshtml`), which the C# language reads as components named after their files, with the MVC reader (`intent.mvc`): a view a `_ViewStart.cshtml` or another view names as its `Layout` is a layout, one an action renders (`View(...)`) or a Razor Page (`@page`) is a page, and any other is a plain component, a partial.

## verified-page

The Cart page has the Page stereotype, and its `.razor` file has an `@page` directive.

```json case
{ "phase": 6, "kinds": ["component.kind"], "traces": ["ESC-FE-08", "ESC-FE-11"], "requirements": ["R2", "R38"], "packs": ["intent.core", "intent.ui"], "language": "csharp" }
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
@inject BasketState Basket

<PageTitle>Shopping Bag | AdventureWorks</PageTitle>

<div class="cart">
    <a href="checkout" class="button button-primary">Check out</a>
</div>
```

```json expect
{
  "claims": [
    { "kind": "component.kind", "element": "cart-page", "outcome": "verified",
      "expected": "Page", "actual": "Page", "at": "src/WebApp/Components/Pages/Cart/CartPage.razor:1" }
  ]
}
```

## contradicted-page-not-modelled

The code's `@page` makes `CartPage` a page, and the model has it as a plain Component, with no Page stereotype (`page.unmodelled`).

```json case
{ "phase": 6, "base": "verified-page", "kinds": ["component.kind"], "traces": ["ESC-FE-11"], "requirements": ["R2", "R14"], "packs": ["intent.core", "intent.ui"], "language": "csharp" }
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
              { "id": "cart-page", "type": "Component", "name": "CartPage" }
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
    { "kind": "component.kind", "element": "cart-page", "outcome": "contradicted",
      "expected": "Component", "actual": "Page", "at": "src/WebApp/Components/Pages/Cart/CartPage.razor:1" }
  ],
  "findings": [
    { "rule": "claim/component.kind", "severity": "error", "subject": "cart-page" }
  ]
}
```

## contradicted-page-without-directive

The model has `CartPage` as a page, and its file has lost its `@page` directive (`page.missing`). With no `@page` and no `LayoutComponentBase`, the reader says, from silence, that it is a plain component.

```json case
{ "phase": 6, "base": "verified-page", "kinds": ["component.kind"], "cases": ["engine/silence"], "traces": ["ESC-FE-11"], "requirements": ["R3"], "packs": ["intent.core", "intent.ui"], "language": "csharp" }
```

```razor file src/WebApp/Components/Pages/Cart/CartPage.razor
@inject BasketState Basket

<PageTitle>Shopping Bag | AdventureWorks</PageTitle>

<div class="cart">
    <a href="checkout" class="button button-primary">Check out</a>
</div>
```

```json expect
{
  "claims": [
    { "kind": "component.kind", "element": "cart-page", "outcome": "contradicted",
      "expected": "Page", "actual": "Component", "fromSilence": true }
  ]
}
```

## verified-layout-code-behind

eShopCustom's `frontend.layout`: a Layout derives `LayoutComponentBase`, here in its code-behind rather than with `@inherits`. The `.razor` file and its `.razor.cs` declare one class in one namespace, so the reader takes them as one component unit (R37): one place, the `.razor` file, rather than ambiguous. It finds the base class in the `.razor.cs` part.

```json case
{ "phase": 6, "base": "verified-page", "without": ["src/WebApp/Components/Pages/Cart/CartPage.razor"], "kinds": ["component.kind"], "traces": ["ESC-FE-10"], "requirements": ["R2", "R37"], "packs": ["intent.core", "intent.ui"], "language": "csharp" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "webapp", "name": "WebApp",
        "elements": [
          { "id": "layout", "type": "Folder", "name": "Layout",
            "children": [
              { "id": "main-layout", "type": "Layout", "name": "MainLayout" }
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

```razor file src/WebApp/Components/Layout/MainLayout.razor
@namespace eShop.WebApp.Components.Layout
<div class="page">
    <main>
        @Body
    </main>
</div>
```

```csharp file src/WebApp/Components/Layout/MainLayout.razor.cs
using Microsoft.AspNetCore.Components;

namespace eShop.WebApp.Components.Layout;

public partial class MainLayout : LayoutComponentBase
{
}
```

```json expect
{
  "claims": [
    { "kind": "component.kind", "element": "main-layout", "outcome": "verified",
      "expected": "Layout", "actual": "Layout", "at": "src/WebApp/Components/Layout/MainLayout.razor:1" }
  ]
}
```

## contradicted-layout-not-derived

The model has `MainLayout` as a Layout, and neither of its files derives `LayoutComponentBase`: the code-behind derives `ComponentBase`. From silence, it is a plain component.

```json case
{ "phase": 6, "base": "verified-layout-code-behind", "kinds": ["component.kind"], "traces": ["ESC-FE-10"], "requirements": ["R3"], "packs": ["intent.core", "intent.ui"], "language": "csharp" }
```

```csharp file src/WebApp/Components/Layout/MainLayout.razor.cs
using Microsoft.AspNetCore.Components;

namespace eShop.WebApp.Components.Layout;

public partial class MainLayout : ComponentBase
{
}
```

```json expect
{
  "claims": [
    { "kind": "component.kind", "element": "main-layout", "outcome": "contradicted",
      "expected": "Layout", "actual": "Component", "fromSilence": true }
  ]
}
```

## contradicted-layout-not-modelled

The other direction of the same check: the code derives `LayoutComponentBase`, and the model has `MainLayout` as a Component, not a Layout.

```json case
{ "phase": 6, "base": "verified-layout-code-behind", "kinds": ["component.kind"], "traces": ["ESC-FE-10"], "requirements": ["R2"], "packs": ["intent.core", "intent.ui"], "language": "csharp" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "webapp", "name": "WebApp",
        "elements": [
          { "id": "layout", "type": "Folder", "name": "Layout",
            "children": [
              { "id": "main-layout", "type": "Component", "name": "MainLayout" }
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
    { "kind": "component.kind", "element": "main-layout", "outcome": "contradicted",
      "expected": "Component", "actual": "Layout", "at": "src/WebApp/Components/Layout/MainLayout.razor:1" }
  ]
}
```

## cant-verify-file-missing

eShopCustom's `component.missing`: the model has a Checkout page with no `Checkout.razor` in scope. The `intent.ui` pack claims each component's type, and its kind waits on it, so the missing component is one finding, its `type.exists`, and the kind it blocks has none (one mismatch, one finding).

```json case
{ "phase": 6, "base": "verified-page", "kinds": ["component.kind"], "cases": ["engine/blocked"], "traces": ["ESC-FE-08"], "requirements": ["R5", "R11"], "packs": ["intent.core", "intent.ui"], "language": "csharp" }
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
                "stereotypes": { "Page": { "Route": "/cart" } } },
              { "id": "checkout-page", "type": "Component", "name": "Checkout",
                "stereotypes": { "Page": { "Route": "/checkout" } } }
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
    { "kind": "component.kind", "element": "checkout-page", "outcome": "cantVerify", "reason": "blocked", "blockedBy": "type.exists" },
    { "kind": "component.kind", "element": "cart-page", "outcome": "verified" }
  ],
  "findings": [
    { "rule": "claim/type.exists", "severity": "error", "subject": "checkout-page" },
    { "rule": "claim/component.kind", "subject": "checkout-page", "count": 0, "note": "A blocked claim has no finding of its own" }
  ]
}
```

## vue-standard-designer

The standard User Interface designer (2.0.0) has Page, Layout and Component element types, each its own kind. In a Vue front end the stock Vue reader (`intent.vue`) reads what the code makes each one: a page is a component a vue-router route record mounts, a layout one whose template hosts a `<RouterView>`, and anything else is a plain component, which it states by saying nothing.

```json case
{ "phase": 6, "kinds": ["component.kind"], "requirements": ["R2", "R38"], "packs": ["intent.core", "intent.ui"], "language": "typescript" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "storefront", "name": "Storefront", "type": "User Interface Package",
        "elements": [
          { "id": "app", "type": "Layout", "name": "App" },
          { "id": "pages", "type": "Folder", "name": "pages", "children": [
            { "id": "cart-page", "type": "Page", "name": "CartPage", "stereotypes": { "Page": { "Route": "/cart" } } }
          ] },
          { "id": "components", "type": "Folder", "name": "components", "children": [
            { "id": "stock-pill", "type": "Component", "name": "StockPill" }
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
import CartPage from './pages/CartPage.vue';

export const routes: RouteRecordRaw[] = [
    { path: '/cart', component: CartPage },
];
```

```vue file src/App.vue
<script setup lang="ts">
import { RouterView } from 'vue-router';
</script>

<template>
    <header>eShop</header>
    <RouterView />
</template>
```

```vue file src/pages/CartPage.vue
<script setup lang="ts">
const title = 'Cart';
</script>
```

```vue file src/components/StockPill.vue
<script setup lang="ts">
defineProps<{ inStock: boolean }>();
</script>
```

```json expect
{
  "claims": [
    { "kind": "component.kind", "element": "app", "outcome": "verified", "expected": "Layout", "actual": "Layout", "at": "src/App.vue:7" },
    { "kind": "component.kind", "element": "cart-page", "outcome": "verified", "expected": "Page", "actual": "Page", "at": "src/router.ts:5" },
    { "kind": "component.kind", "element": "stock-pill", "outcome": "verified", "expected": "Component", "actual": "Component" }
  ]
}
```

## vue-layout-without-router-view

The layout's template no longer hosts a `<RouterView>`: nothing in the code makes `App` a layout, so the model's Layout is contradicted, the code stating a plain component by saying nothing.

```json case
{ "phase": 6, "base": "vue-standard-designer", "kinds": ["component.kind"], "requirements": ["R2", "R14"], "packs": ["intent.core", "intent.ui"], "language": "typescript" }
```

```vue file src/App.vue
<script setup lang="ts">
const brand = 'eShop';
</script>

<template>
    <header>{{ brand }}</header>
    <slot />
</template>
```

```json expect
{
  "claims": [
    { "kind": "component.kind", "element": "app", "outcome": "contradicted", "expected": "Layout", "actual": "Component" }
  ],
  "findings": [
    { "rule": "claim/component.kind", "severity": "error", "subject": "app" }
  ]
}
```

## react-standard-designer

The standard User Interface designer (2.0.0) read against a React front end by the stock React reader (`intent.react`). A page is a component a react-router route mounts: here a route object's `element` in `createBrowserRouter`. A layout is one that renders an `<Outlet />`, even when a route with child routes mounts it, since that route is its children's. Anything else is a plain component, which it states by saying nothing. A Dialog can't be told from a component's own code, so that kind has no rule.

```json case
{ "phase": 6, "kinds": ["component.kind"], "requirements": ["R2", "R38"], "packs": ["intent.core", "intent.ui"], "language": "typescript" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "storefront", "name": "Storefront", "type": "User Interface Package",
        "elements": [
          { "id": "app", "type": "Layout", "name": "App" },
          { "id": "pages", "type": "Folder", "name": "pages", "children": [
            { "id": "cart-page", "type": "Page", "name": "CartPage", "stereotypes": { "Page": { "Route": "/cart" } } }
          ] },
          { "id": "components", "type": "Folder", "name": "components", "children": [
            { "id": "stock-pill", "type": "Component", "name": "StockPill" },
            { "id": "confirm-dialog", "type": "Dialog", "name": "ConfirmDialog" }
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

```tsx file src/main.tsx
import { createRoot } from 'react-dom/client';
import { createBrowserRouter, RouterProvider } from 'react-router-dom';
import App from './App';
import CartPage from './pages/CartPage';

const router = createBrowserRouter([
    { path: '/', element: <App />, children: [
        { path: 'cart', element: <CartPage /> },
    ] },
]);

createRoot(document.getElementById('root')!).render(<RouterProvider router={router} />);
```

```tsx file src/App.tsx
import { Outlet } from 'react-router-dom';

export default function App() {
    return (
        <>
            <header>eShop</header>
            <Outlet />
        </>
    );
}
```

```tsx file src/pages/CartPage.tsx
export default function CartPage() {
    return <h1>Cart</h1>;
}
```

```tsx file src/components/StockPill.tsx
export const StockPill = ({ inStock }: { inStock: boolean }) => <span>{inStock ? 'In stock' : 'Sold out'}</span>;
```

```tsx file src/components/ConfirmDialog.tsx
export function ConfirmDialog({ onClose }: { onClose(): void }) {
    return <dialog open><button onClick={onClose}>OK</button></dialog>;
}
```

```json expect
{
  "claims": [
    { "kind": "component.kind", "element": "app", "outcome": "verified", "expected": "Layout", "actual": "Layout", "at": "src/App.tsx:7" },
    { "kind": "component.kind", "element": "cart-page", "outcome": "verified", "expected": "Page", "actual": "Page", "at": "src/main.tsx:8" },
    { "kind": "component.kind", "element": "stock-pill", "outcome": "verified", "expected": "Component", "actual": "Component" },
    { "kind": "component.kind", "element": "confirm-dialog", "outcome": "cantVerify", "reason": "noRule" }
  ]
}
```

## react-layout-without-outlet

The layout no longer renders an `<Outlet />`, so the route at `/` that mounts it shows it and never its child routes: the code makes `App` a page, and the model's Layout is contradicted.

```json case
{ "phase": 6, "base": "react-standard-designer", "kinds": ["component.kind"], "requirements": ["R2", "R14"], "packs": ["intent.core", "intent.ui"], "language": "typescript" }
```

```tsx file src/App.tsx
export default function App() {
    return <header>eShop</header>;
}
```

```json expect
{
  "claims": [
    { "kind": "component.kind", "element": "app", "outcome": "contradicted", "expected": "Layout", "actual": "Page", "at": "src/main.tsx:7" }
  ],
  "findings": [
    { "rule": "claim/component.kind", "severity": "error", "subject": "app" }
  ]
}
```

## react-page-not-routed

The cart page lost its route, and it is no layout, so the code states, by saying nothing, that it is a plain component.

```json case
{ "phase": 6, "base": "react-standard-designer", "kinds": ["component.kind"], "cases": ["engine/silence"], "requirements": ["R3"], "packs": ["intent.core", "intent.ui"], "language": "typescript" }
```

```tsx file src/main.tsx
import { createRoot } from 'react-dom/client';
import { createBrowserRouter, RouterProvider } from 'react-router-dom';
import App from './App';

const router = createBrowserRouter([
    { path: '/', element: <App />, children: [] },
]);

createRoot(document.getElementById('root')!).render(<RouterProvider router={router} />);
```

```json expect
{
  "claims": [
    { "kind": "component.kind", "element": "cart-page", "outcome": "contradicted", "expected": "Page", "actual": "Component", "fromSilence": true }
  ]
}
```

## react-component-forms

Every way React declares a component is one: a class extending `React.Component`, a function wrapped in `forwardRef`, and an anonymous default export, named for its file. A data router's route mounts a page through its `Component`, or lazily through `lazy: () => import(...)`, whose file's component is the page.

```json case
{ "phase": 6, "kinds": ["component.kind"], "requirements": ["R2", "R38"], "packs": ["intent.core", "intent.ui"], "language": "typescript" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "storefront", "name": "Storefront", "type": "User Interface Package",
        "elements": [
          { "id": "orders-page", "type": "Page", "name": "OrdersPage", "stereotypes": { "Page": { "Route": "/orders" } } },
          { "id": "about-page", "type": "Page", "name": "AboutPage", "stereotypes": { "Page": { "Route": "/about" } } },
          { "id": "search-box", "type": "Component", "name": "SearchBox" }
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

```jsx file src/router.jsx
import { createBrowserRouter } from 'react-router-dom';
import OrdersPage from './OrdersPage';

export const router = createBrowserRouter([
    { path: '/orders', Component: OrdersPage },
    { path: '/about', lazy: () => import('./AboutPage') },
]);
```

```jsx file src/OrdersPage.jsx
import React from 'react';
import { SearchBox } from './SearchBox';

export default class OrdersPage extends React.Component {
    render() {
        return <section><SearchBox /></section>;
    }
}
```

```jsx file src/AboutPage.jsx
export default function () {
    return <h1>About</h1>;
}
```

```tsx file src/SearchBox.tsx
import { forwardRef } from 'react';

export const SearchBox = forwardRef<HTMLInputElement>(function SearchBox(_, ref) {
    return <input ref={ref} type="search" />;
});
```

```json expect
{
  "claims": [
    { "kind": "type.exists", "element": "about-page", "outcome": "verified", "at": "src/AboutPage.jsx:1" },
    { "kind": "component.kind", "element": "orders-page", "outcome": "verified", "actual": "Page", "at": "src/router.jsx:5" },
    { "kind": "component.kind", "element": "about-page", "outcome": "verified", "actual": "Page", "at": "src/router.jsx:6" },
    { "kind": "component.kind", "element": "search-box", "outcome": "verified", "actual": "Component" }
  ]
}
```

## react-and-vue-side-by-side

One front end with a Vue component and a React component, and a C# Razor one beside them. Each stock reader answers only for its own code: the Vue reader's `<RouterView>` makes the Vue shell a layout, the React reader's route makes the React page a page, and Blazor's `@page` the Razor one. No reader claims another's component.

```json case
{ "phase": 6, "kinds": ["component.kind"], "requirements": ["R2", "R38"], "packs": ["intent.core", "intent.ui"], "language": "typescript" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "storefront", "name": "Storefront", "type": "User Interface Package",
        "elements": [
          { "id": "vue-shell", "type": "Layout", "name": "VueShell" },
          { "id": "react-page", "type": "Page", "name": "ReactPage", "stereotypes": { "Page": { "Route": "/react" } } },
          { "id": "razor-page", "type": "Page", "name": "RazorPage", "stereotypes": { "Page": { "Route": "/razor" } } }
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

```vue file src/VueShell.vue
<template>
    <RouterView />
</template>
```

```tsx file src/routes.tsx
import { Route, Routes } from 'react-router-dom';
import ReactPage from './ReactPage';

export function AppRoutes() {
    return (
        <Routes>
            <Route path="/react" element={<ReactPage />} />
        </Routes>
    );
}
```

```tsx file src/ReactPage.tsx
export default function ReactPage() {
    return <p>React</p>;
}
```

```razor file src/RazorPage.razor
@page "/razor"
<p>Razor</p>
```

```json expect
{
  "claims": [
    { "kind": "component.kind", "element": "vue-shell", "outcome": "verified", "actual": "Layout", "at": "src/VueShell.vue:2" },
    { "kind": "component.kind", "element": "react-page", "outcome": "verified", "actual": "Page", "at": "src/routes.tsx:7" },
    { "kind": "component.kind", "element": "razor-page", "outcome": "verified", "actual": "Page" }
  ]
}
```

## mvc-views

eShop's Identity site: `_ViewStart.cshtml` names `_Layout` as every view's layout, `HomeController.Index` renders its own view (`View()`), `AccountController.Login` renders `Redirect` through a controller extension method of the code's own (`this.LoadingPage("Redirect", url)`, whose body is `controller.View(viewName, ...)`), `_Nav` is a partial the layout renders, and `Privacy` is a Razor Page. A dialog can't be told from a view's own code. `_ViewStart.cshtml` and `_ViewImports.cshtml` hold no view, so they are no type.

```json case
{ "phase": 6, "kinds": ["component.kind"], "requirements": ["R2", "R38"], "packs": ["intent.core", "intent.ui"], "language": "csharp" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "ui", "name": "Identity.API", "type": "User Interface Package",
        "elements": [
          { "id": "views", "type": "Folder", "name": "Views", "children": [
            { "id": "home", "type": "Folder", "name": "Home", "children": [
              { "id": "home-index", "type": "Page", "name": "Index", "stereotypes": { "Page": { } } }
            ] },
            { "id": "shared", "type": "Folder", "name": "Shared", "children": [
              { "id": "layout", "type": "Layout", "name": "_Layout" },
              { "id": "nav", "type": "Component", "name": "_Nav" },
              { "id": "redirect", "type": "Page", "name": "Redirect", "stereotypes": { "Page": { } } },
              { "id": "confirm", "type": "Dialog", "name": "_Confirm" }
            ] }
          ] },
          { "id": "pages", "type": "Folder", "name": "Pages", "children": [
            { "id": "privacy", "type": "Page", "name": "Privacy", "stereotypes": { "Page": { } } }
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

```xml file src/Identity.API/Identity.API.csproj
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
  </PropertyGroup>
</Project>
```

```csharp file src/Identity.API/Program.cs
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();
var app = builder.Build();
app.MapDefaultControllerRoute();
app.MapRazorPages();
app.Run();
```

```csharp file src/Identity.API/Quickstart/HomeController.cs
namespace Identity.API.Quickstart;

public class HomeController : Controller
{
    public IActionResult Index() => View();
}
```

```csharp file src/Identity.API/Quickstart/AccountController.cs
namespace Identity.API.Quickstart;

public class AccountController : Controller
{
    [HttpPost]
    public IActionResult Login(string returnUrl) => this.LoadingPage("Redirect", returnUrl);
}

public static class Extensions
{
    public static IActionResult LoadingPage(this Controller controller, string viewName, string redirectUri) =>
        controller.View(viewName, new RedirectViewModel { RedirectUrl = redirectUri });
}

public class RedirectViewModel
{
    public string RedirectUrl { get; set; }
}
```

```cshtml file src/Identity.API/Views/_ViewStart.cshtml
@{
    Layout = "_Layout";
}
```

```cshtml file src/Identity.API/Views/_ViewImports.cshtml
@using Identity.API.Quickstart
@addTagHelper *, Microsoft.AspNetCore.Mvc.TagHelpers
```

```cshtml file src/Identity.API/Views/Home/Index.cshtml
<h1>Welcome to Identity</h1>
```

```cshtml file src/Identity.API/Views/Shared/_Layout.cshtml
<!DOCTYPE html>
<html lang="en">
<body>
    <partial name="_Nav" />
    <div class="container body-container">@RenderBody()</div>
</body>
</html>
```

```cshtml file src/Identity.API/Views/Shared/_Nav.cshtml
<nav class="navbar"><a href="~/">Identity</a></nav>
```

```cshtml file src/Identity.API/Views/Shared/Redirect.cshtml
@model RedirectViewModel
<meta http-equiv="refresh" content="0;url=@Model.RedirectUrl" data-url="@Model.RedirectUrl">
```

```cshtml file src/Identity.API/Views/Shared/_Confirm.cshtml
<div class="modal"><button>OK</button></div>
```

```cshtml file src/Identity.API/Pages/Privacy.cshtml
@page
<h1>Privacy</h1>
```

```json expect
{
  "claims": [
    { "kind": "component.kind", "element": "layout", "outcome": "verified", "expected": "Layout", "actual": "Layout", "at": "src/Identity.API/Views/_ViewStart.cshtml:2" },
    { "kind": "component.kind", "element": "home-index", "outcome": "verified", "expected": "Page", "actual": "Page", "at": "src/Identity.API/Quickstart/HomeController.cs:5" },
    { "kind": "component.kind", "element": "redirect", "outcome": "verified", "expected": "Page", "actual": "Page", "at": "src/Identity.API/Quickstart/AccountController.cs:6" },
    { "kind": "component.kind", "element": "nav", "outcome": "verified", "expected": "Component", "actual": "Component", "at": "src/Identity.API/Views/Shared/_Layout.cshtml:4" },
    { "kind": "component.kind", "element": "privacy", "outcome": "verified", "expected": "Page", "actual": "Page", "at": "src/Identity.API/Pages/Privacy.cshtml:1" },
    { "kind": "component.kind", "element": "confirm", "outcome": "cantVerify", "reason": "noRule" }
  ]
}
```

## mvc-view-no-longer-rendered

A planted drift: `HomeController.Index` now redirects instead of rendering its view. Nothing renders `Views/Home/Index.cshtml` or names it as a layout, so it states, by saying nothing, that it is a plain component: one finding. The model leaves the dialog out, so its can't-verify row doesn't stand beside it.

```json case
{ "phase": 6, "base": "mvc-views", "kinds": ["component.kind"], "cases": ["engine/silence"], "requirements": ["R3", "R14"], "packs": ["intent.core", "intent.ui"], "language": "csharp" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "ui", "name": "Identity.API", "type": "User Interface Package",
        "elements": [
          { "id": "views", "type": "Folder", "name": "Views", "children": [
            { "id": "home", "type": "Folder", "name": "Home", "children": [
              { "id": "home-index", "type": "Page", "name": "Index", "stereotypes": { "Page": { } } }
            ] },
            { "id": "shared", "type": "Folder", "name": "Shared", "children": [
              { "id": "layout", "type": "Layout", "name": "_Layout" },
              { "id": "nav", "type": "Component", "name": "_Nav" },
              { "id": "redirect", "type": "Page", "name": "Redirect", "stereotypes": { "Page": { } } }
            ] }
          ] },
          { "id": "pages", "type": "Folder", "name": "Pages", "children": [
            { "id": "privacy", "type": "Page", "name": "Privacy", "stereotypes": { "Page": { } } }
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

```csharp file src/Identity.API/Quickstart/HomeController.cs
namespace Identity.API.Quickstart;

public class HomeController : Controller
{
    public IActionResult Index() => RedirectToAction("Login", "Account");
}
```

```json expect
{
  "claims": [
    { "kind": "component.kind", "element": "home-index", "outcome": "contradicted", "expected": "Page", "actual": "Component", "fromSilence": true }
  ],
  "findings": [
    { "rule": "claim/component.kind", "severity": "error", "subject": "home-index" },
    { "rule": "scope/coverage", "severity": "info" }
  ],
  "noOtherFindings": true
}
```

## mvc-view-configuration-states-nothing

What isn't a view states nothing: with the opt-in rules for unmodelled types and files on, a Razor Pages site whose every page, layout and partial is modelled reports nothing for its `_ViewStart.cshtml` and `_ViewImports.cshtml`, which configure the views of their folder and hold no view of their own.

```json case
{ "phase": 6, "kinds": ["component.kind"], "cases": ["optin/unmodelled.type", "optin/unmodelled.file"], "requirements": ["R2", "R38", "R49"], "packs": ["intent.core", "intent.ui"], "language": "csharp" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "ui", "name": "Web", "type": "User Interface Package",
        "elements": [
          { "id": "pages", "type": "Folder", "name": "Pages", "children": [
            { "id": "index", "type": "Page", "name": "Index", "stereotypes": { "Page": { "Route": "/" } } },
            { "id": "shared", "type": "Folder", "name": "Shared", "children": [
              { "id": "layout", "type": "Layout", "name": "_Layout" },
              { "id": "row", "type": "Component", "name": "_Row" }
            ] }
          ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Web", "type": "Root Folder",
        "stereotypes": {
          "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] }
        },
        "elements": [
          { "id": "must-be-modelled", "type": "Must Be Modelled", "name": "Must Be Modelled", "stereotypes": { "Must Be Modelled": { "What": ["Types", "Files"] } } }
        ] }]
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

```cshtml file src/Web/Pages/_ViewImports.cshtml
@namespace Web.Pages
@addTagHelper *, Microsoft.AspNetCore.Mvc.TagHelpers
```

```cshtml file src/Web/Pages/_ViewStart.cshtml
@{
    Layout = "_Layout";
}
```

```cshtml file src/Web/Pages/Index.cshtml
@page
<h1>Orders</h1>
<partial name="_Row" />
```

```cshtml file src/Web/Pages/Shared/_Layout.cshtml
<main>@RenderBody()</main>
```

```cshtml file src/Web/Pages/Shared/_Row.cshtml
<tr><td>Order</td></tr>
```

```json expect
{
  "claims": [
    { "kind": "component.kind", "element": "index", "outcome": "verified", "actual": "Page", "at": "src/Web/Pages/Index.cshtml:1" },
    { "kind": "component.kind", "element": "layout", "outcome": "verified", "actual": "Layout", "at": "src/Web/Pages/_ViewStart.cshtml:2" },
    { "kind": "component.kind", "element": "row", "outcome": "verified", "actual": "Component", "at": "src/Web/Pages/Index.cshtml:3" }
  ],
  "findings": [
    { "rule": "scope/coverage", "severity": "info" }
  ],
  "noOtherFindings": true
}
```

## maui-views

A .NET MAUI app's views (`intent.maui`), each what the first framework base on its base chain makes it: a `Shell` or a page host (`NavigationPage`, `TabbedPage`, `FlyoutPage`) is a Layout, a `ContentPage` a Page, CommunityToolkit.Maui's `Popup` a Dialog, a view (`ContentView`, `Grid`, ...) a Component. `CatalogView`'s code-behind is written with no base: its XAML's root, the app's own `PageBase`, is its base, as the XAML compiler gives it. MAUI is in the code through the views' XAML namespace.

```json case
{ "phase": 6, "kinds": ["component.kind"], "requirements": ["R2", "R38"], "packs": ["intent.core", "intent.ui"], "language": "csharp" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "ui", "name": "Shop", "type": "User Interface Package",
        "elements": [
          { "id": "shell", "type": "Layout", "name": "AppShell" },
          { "id": "host", "type": "Layout", "name": "DetailHost" },
          { "id": "catalog", "type": "Page", "name": "CatalogView", "stereotypes": { "Page": { } } },
          { "id": "confirm", "type": "Dialog", "name": "ConfirmPopup" },
          { "id": "badge", "type": "Component", "name": "BadgeView" }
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
<Shell x:Class="Shop.AppShell" xmlns="http://schemas.microsoft.com/dotnet/2021/maui" xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml">
</Shell>
```

```csharp file src/Shop/AppShell.xaml.cs
namespace Shop;

public partial class AppShell : Shell
{
}
```

```csharp file src/Shop/Views/Views.cs
namespace Shop.Views;

public abstract class PageBase : ContentPage
{
}

public class DetailHost : NavigationPage
{
}

public class ConfirmPopup : Popup
{
}

public class BadgeView : Grid
{
}
```

```xml file src/Shop/Views/CatalogView.xaml
<views:PageBase x:Class="Shop.Views.CatalogView"
                xmlns="http://schemas.microsoft.com/dotnet/2021/maui"
                xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml"
                xmlns:views="clr-namespace:Shop.Views">
    <views:BadgeView />
</views:PageBase>
```

```csharp file src/Shop/Views/CatalogView.xaml.cs
namespace Shop.Views;

public partial class CatalogView
{
}
```

```json expect
{
  "claims": [
    { "kind": "component.kind", "element": "shell", "outcome": "verified", "actual": "Layout", "at": "src/Shop/AppShell.xaml:1" },
    { "kind": "component.kind", "element": "host", "outcome": "verified", "actual": "Layout", "at": "src/Shop/Views/Views.cs:7" },
    { "kind": "component.kind", "element": "catalog", "outcome": "verified", "actual": "Page", "at": "src/Shop/Views/CatalogView.xaml:1" },
    { "kind": "component.kind", "element": "confirm", "outcome": "verified", "actual": "Dialog", "at": "src/Shop/Views/Views.cs:11" },
    { "kind": "component.kind", "element": "badge", "outcome": "verified", "actual": "Component", "at": "src/Shop/Views/Views.cs:15" }
  ],
  "others": "verified",
  "noOtherFindings": true
}
```

## maui-view-modelled-as-a-page

A planted drift: the badge, a `Grid`, is modelled as a Page. One finding, its kind's, naming the base that makes it a Component.

```json case
{ "phase": 6, "base": "maui-views", "kinds": ["component.kind"], "requirements": ["R3", "R14"], "packs": ["intent.core", "intent.ui"], "language": "csharp" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "ui", "name": "Shop", "type": "User Interface Package",
        "elements": [
          { "id": "shell", "type": "Layout", "name": "AppShell" },
          { "id": "host", "type": "Layout", "name": "DetailHost" },
          { "id": "catalog", "type": "Page", "name": "CatalogView", "stereotypes": { "Page": { } } },
          { "id": "confirm", "type": "Dialog", "name": "ConfirmPopup" },
          { "id": "badge", "type": "Page", "name": "BadgeView", "stereotypes": { "Page": { } } }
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

```json expect
{
  "claims": [
    { "kind": "component.kind", "element": "badge", "outcome": "contradicted", "expected": "Page", "actual": "Component" }
  ],
  "findings": [
    { "rule": "claim/component.kind", "severity": "error", "subject": "badge", "messageContains": "`BadgeView` component kind: model `Page`, code `Component`. `BadgeView` derives from `Grid`. Model it as a Component." }
  ],
  "noOtherFindings": true
}
```

## wpf-page-isnt-mauis

What another XAML framework writes states nothing to MAUI's reader: a WPF page (XAML 2006, no MAUI in the code) is read as the markup half of its class, but its kind is left to a WPF reader the engine doesn't have.

```json case
{ "phase": 6, "kinds": ["component.kind"], "cases": ["engine/noRule"], "requirements": ["R3", "R38"], "packs": ["intent.core", "intent.ui"], "language": "csharp" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "ui", "name": "Desk", "type": "User Interface Package",
        "elements": [ { "id": "orders", "type": "Page", "name": "OrdersPage", "stereotypes": { "Page": { } } } ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Desk", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```xml file src/Desk/OrdersPage.xaml
<Page x:Class="Desk.OrdersPage"
      xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
      xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
    <Grid />
</Page>
```

```csharp file src/Desk/OrdersPage.xaml.cs
namespace Desk;

public partial class OrdersPage
{
}
```

```json expect
{
  "claims": [
    { "kind": "type.exists", "element": "orders", "outcome": "verified" },
    { "kind": "component.kind", "element": "orders", "outcome": "cantVerify", "reason": "noRule" }
  ]
}
```

## angular-standard-designer

The standard User Interface designer (2.0.0) read against an Angular front end by the stock Angular reader (`intent.angular`). A component is a class its `@Component` decorator declares; its template is the `.html` file its `templateUrl` names, which Angular claims file by file (code-reader.md, Claimed files), or its inline `template`. A tag a component's `selector` matches renders it. The router's tables are read from `provideRouter`, following `loadChildren` into the file it loads, so `OrderPage` is at `/orders/{id}`, and a static redirect sends the footer's `/` link on to `/cart`. `App` is bootstrapped and hosts a `<router-outlet>`: a Layout. A component a dialog service opens (`inject(Dialog).open(ConfirmDialog)`) is a Dialog. With `withComponentInputBinding()`, an input named like a `:param` is a route parameter and any other input of a routed component a query parameter; `model()` is two-way. A field `inject(X)` initializes is an `X`, so `this.orderApi.getOrdersResource()` in a field initializer calls the proxy. A proxy's `httpResource(() => '/api/orders')` is a GET, an `Observable<T>` return is `T`, a method's `<T = Order>` with no parameter to fix it is `Order`, and the absolute URL its requests start with is its Base URL. Security has no standard Angular reading: `None` holds from silence where no guard is on the route.

```json case
{ "phase": "later", "kinds": ["component.kind", "page.route", "page.title", "intent.uses", "intent.target", "intent.navigates", "intent.invokes", "intent.opens", "property.bindable", "property.route", "property.query", "proxy.verb", "proxy.route", "proxy.baseUrl", "operation.returns", "security"], "requirements": ["R2", "R38"], "packs": ["intent.core", "intent.ui"], "language": "typescript" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "shop", "name": "Shop", "type": "User Interface Package",
        "elements": [
          { "id": "app", "type": "Layout", "name": "App" },
          { "id": "footer", "type": "Component", "name": "Footer" },
          { "id": "cart-page", "type": "Page", "name": "CartPage", "stereotypes": { "Page": { "Route": "/cart", "Title": "Cart" } } },
          { "id": "cart-line", "type": "Component", "name": "CartLine", "children": [
            { "id": "cart-line-label", "type": "Property", "name": "label", "typeRef": { "type": "string" } },
            { "id": "cart-line-quantity", "type": "Property", "name": "quantity", "typeRef": { "type": "int" }, "stereotypes": { "Bindable": {} } }
          ] },
          { "id": "order-page", "type": "Page", "name": "OrderPage", "stereotypes": { "Page": { "Route": "/orders/{id}", "Title": "Order" } }, "children": [
            { "id": "order-page-id", "type": "Property", "name": "id", "typeRef": { "type": "string" }, "stereotypes": { "Route Parameter": {} } },
            { "id": "order-page-tab", "type": "Property", "name": "tab", "typeRef": { "type": "string" }, "stereotypes": { "Query Parameter": {} } }
          ] },
          { "id": "confirm-dialog", "type": "Dialog", "name": "ConfirmDialog" },
          { "id": "cart-store", "type": "Store", "name": "CartStore", "stereotypes": { "Implementation": { "Path": "app/cart.store.ts" } } },
          { "id": "order-api", "type": "Proxy", "name": "OrderApi", "stereotypes": { "Implementation": { "Path": "app/order-api.ts" } }, "children": [
            { "id": "get-orders-resource", "type": "Proxy Operation", "name": "getOrdersResource", "stereotypes": { "HTTP Request": { "Verb": "GET", "Route": "api/orders" } } },
            { "id": "get-orders", "type": "Proxy Operation", "name": "getOrders", "typeRef": { "element": "order", "collection": true }, "stereotypes": { "HTTP Request": { "Verb": "GET", "Route": "api/orders/all" } } },
            { "id": "get-order", "type": "Proxy Operation", "name": "getOrder", "typeRef": { "element": "order" }, "stereotypes": { "HTTP Request": { "Verb": "GET", "Route": "api/orders/{id}" } }, "children": [
              { "id": "get-order-id", "type": "Parameter", "name": "id", "typeRef": { "type": "string" } }
            ] }
          ] },
          { "id": "photon-api", "type": "Proxy", "name": "PhotonApi", "stereotypes": { "Implementation": { "Path": "app/photon-api.ts" }, "Base URL": { "Url": "https://photon.example.com" } }, "children": [
            { "id": "photon-search", "type": "Proxy Operation", "name": "search", "stereotypes": { "HTTP Request": { "Verb": "GET", "Route": "api" } }, "children": [
              { "id": "photon-search-q", "type": "Parameter", "name": "q", "typeRef": { "type": "string" } }
            ] }
          ] },
          { "id": "order", "type": "Contract", "name": "Order", "children": [
            { "id": "order-id", "type": "Property", "name": "id", "typeRef": { "type": "string" } },
            { "id": "order-status", "type": "Property", "name": "status", "typeRef": { "element": "order-status-enum", "nullable": true } },
            { "id": "order-lang", "type": "Property", "name": "lang", "typeRef": { "type": "string" } }
          ] },
          { "id": "coupon-check", "type": "Contract", "name": "CouponCheck", "children": [
            { "id": "coupon-check-valid", "type": "Property", "name": "valid", "typeRef": { "type": "bool" } },
            { "id": "coupon-check-message", "type": "Property", "name": "message", "typeRef": { "type": "string", "nullable": true } }
          ] },
          { "id": "order-status-enum", "type": "Enum", "name": "OrderStatus", "children": [
            { "id": "order-status-open", "type": "Enum-Literal", "name": "open" },
            { "id": "order-status-shipped", "type": "Enum-Literal", "name": "shipped" }
          ] },
          { "id": "role", "type": "Enum", "name": "Role", "children": [
            { "id": "role-customer", "type": "Enum-Literal", "name": "CUSTOMER" },
            { "id": "role-admin", "type": "Enum-Literal", "name": "ADMIN" }
          ] }
        ]
      }],
      "associations": [
        { "id": "app-footer", "type": "Composition", "source": { "element": "app" }, "target": { "element": "footer" } },
        { "id": "footer-home", "type": "Navigation", "source": { "element": "footer" }, "target": { "element": "cart-page" } },
        { "id": "cart-lines", "type": "Composition", "source": { "element": "cart-page" }, "target": { "element": "cart-line" } },
        { "id": "cart-orders", "type": "Navigation", "source": { "element": "cart-page" }, "target": { "element": "order-page" } },
        { "id": "cart-confirm", "type": "Show Dialog", "source": { "element": "cart-page" }, "target": { "element": "confirm-dialog" } },
        { "id": "cart-store-use", "type": "Uses", "source": { "element": "cart-page" }, "target": { "element": "cart-store" } },
        { "id": "cart-calls-orders", "type": "Call Service Operation Action", "source": { "element": "cart-page" }, "target": { "element": "get-orders-resource" } },
        { "id": "order-calls-order", "type": "Call Service Operation Action", "source": { "element": "order-page" }, "target": { "element": "get-order" } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "shop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```typescript file src/main.ts
import { bootstrapApplication } from '@angular/platform-browser';
import { App } from './app/app';
import { appConfig } from './app/app.config';

bootstrapApplication(App, appConfig);
```

```typescript file src/app/app.config.ts
import { ApplicationConfig } from '@angular/core';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { routes } from './app.routes';

export const appConfig: ApplicationConfig = {
    providers: [provideRouter(routes, withComponentInputBinding())],
};
```

```typescript file src/app/app.routes.ts
import { Routes } from '@angular/router';
import { CartPage } from './cart/cart-page';

export const routes: Routes = [
    { path: '', pathMatch: 'full', redirectTo: 'cart' },
    { path: 'cart', title: 'Cart', component: CartPage },
    { path: 'orders', loadChildren: () => import('./orders/orders.routes').then((m) => m.ORDER_ROUTES) },
];
```

```typescript file src/app/orders/orders.routes.ts
import { Routes } from '@angular/router';

export const ORDER_ROUTES: Routes = [
    { path: ':id', title: 'Order', loadComponent: () => import('./order-page').then((m) => m.OrderPage) },
];
```

```typescript file src/app/app.ts
import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { Footer } from './footer';

@Component({ selector: 'app-root', imports: [RouterOutlet, Footer], templateUrl: './app.html' })
export class App {}
```

```html file src/app/app.html
<main>
  <router-outlet />
</main>
<app-footer />
```

```typescript file src/app/footer.ts
import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({ selector: 'app-footer', imports: [RouterLink], template: `<footer><a routerLink="/">Home</a></footer>` })
export class Footer {}
```

```typescript file src/app/cart/cart-page.ts
import { Component, inject } from '@angular/core';
import { Dialog } from '@angular/cdk/dialog';
import { RouterLink } from '@angular/router';
import { CartLine } from './cart-line';
import { CartStore } from '../cart.store';
import { OrderApi } from '../order-api';
import { ConfirmDialog } from '../confirm-dialog';

@Component({ selector: 'app-cart-page', imports: [CartLine, RouterLink], templateUrl: './cart-page.html' })
export class CartPage {
    private readonly dialog = inject(Dialog);
    private readonly orderApi = inject(OrderApi);
    protected readonly store = inject(CartStore);
    protected readonly orders = this.orderApi.getOrdersResource();

    protected clear(): void {
        this.dialog.open(ConfirmDialog, { data: { message: 'Clear the cart?' } });
    }
}
```

```html file src/app/cart/cart-page.html
<h1>Cart</h1>
@for (line of store.lines(); track line.id) {
  <app-cart-line [label]="line.name" [(quantity)]="line.quantity" />
}
@if (orders.value(); as list) {
  @for (order of list; track order.id) {
    <a [routerLink]="['/orders', order.id]">{{ order.id }}</a>
  }
}
<button (click)="clear()">Clear</button>
```

```typescript file src/app/cart/cart-line.ts
import { Component, input, model } from '@angular/core';

@Component({ selector: 'app-cart-line', template: `<span>{{ label() }}</span><input type="number" [value]="quantity()" />` })
export class CartLine {
    readonly label = input.required<string>();
    readonly quantity = model(1);
}
```

```typescript file src/app/orders/order-page.ts
import { Component, inject, input } from '@angular/core';
import { OrderApi } from '../order-api';

@Component({ selector: 'app-order-page', templateUrl: './order-page.html' })
export class OrderPage {
    private readonly api = inject(OrderApi);
    readonly id = input.required<string>();
    readonly tab = input<string>('summary');

    protected load() {
        return this.api.getOrder(this.id());
    }
}
```

```html file src/app/orders/order-page.html
<h1>Order {{ id() }}</h1>
```

```typescript file src/app/confirm-dialog.ts
import { Component, inject } from '@angular/core';
import { DialogRef } from '@angular/cdk/dialog';

@Component({ selector: 'app-confirm-dialog', template: `<p>Sure?</p><button (click)="ref.close()">OK</button>` })
export class ConfirmDialog {
    protected readonly ref = inject(DialogRef);
}
```

```typescript file src/app/cart.store.ts
import { Injectable, signal } from '@angular/core';

@Injectable({ providedIn: 'root' })
export class CartStore {
    readonly lines = signal<{ id: string; name: string; quantity: number }[]>([]);
}
```

```typescript file src/app/order-api.ts
import { Injectable, inject } from '@angular/core';
import { HttpClient, httpResource } from '@angular/common/http';
import { Observable } from 'rxjs';
import { Order } from './order.models';

@Injectable({ providedIn: 'root' })
export class OrderApi {
    private readonly http = inject(HttpClient);

    getOrdersResource() {
        return httpResource<Order[]>(() => '/api/orders');
    }

    getOrders<T = Order>(): Observable<T[]> {
        return this.http.get<T[]>('/api/orders/all');
    }

    getOrder(id: string): Observable<Order> {
        return this.http.get<Order>(`/api/orders/${id}`);
    }
}
```

```typescript file src/app/photon-api.ts
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

@Injectable({ providedIn: 'root' })
export class PhotonApi {
    private readonly http = inject(HttpClient);
    private readonly baseUrl = 'https://photon.example.com';

    search(q: string): Observable<unknown> {
        return this.http.get(this.baseUrl + '/api', { params: { q } });
    }
}
```

```typescript file src/app/order.models.ts
export type OrderStatus = 'open' | 'shipped' | null;

export const ROLES = { CUSTOMER: 'CUSTOMER', ADMIN: 'ADMIN' } as const;

export type Role = (typeof ROLES)[keyof typeof ROLES];

export interface Order {
    id: string;
    status: OrderStatus;
    lang: 'en';
}

export type CouponCheck = { valid: true; code: string } | { valid: false; message: string };
```

```json expect
{
  "claims": [
    { "kind": "component.kind", "element": "app", "outcome": "verified", "expected": "Layout", "actual": "Layout" },
    { "kind": "component.kind", "element": "cart-page", "outcome": "verified", "expected": "Page", "actual": "Page" },
    { "kind": "component.kind", "element": "order-page", "outcome": "verified", "expected": "Page", "actual": "Page" },
    { "kind": "component.kind", "element": "confirm-dialog", "outcome": "verified", "expected": "Dialog", "actual": "Dialog" },
    { "kind": "component.kind", "element": "cart-line", "outcome": "verified", "expected": "Component" },
    { "kind": "page.route", "element": "order-page", "outcome": "verified", "actual": "orders/{id}" },
    { "kind": "page.title", "element": "cart-page", "outcome": "verified", "actual": "Cart" },
    { "kind": "intent.uses", "element": "app-footer", "outcome": "verified", "at": "src/app/app.html:4" },
    { "kind": "intent.target", "element": "cart-lines", "outcome": "verified" },
    { "kind": "intent.navigates", "element": "footer-home", "outcome": "verified" },
    { "kind": "intent.navigates", "element": "cart-orders", "outcome": "verified", "at": "src/app/cart/cart-page.html:7" },
    { "kind": "intent.opens", "element": "cart-confirm", "outcome": "verified", "at": "src/app/cart/cart-page.ts:17" },
    { "kind": "intent.uses", "element": "cart-store-use", "outcome": "verified" },
    { "kind": "intent.invokes", "element": "cart-calls-orders", "outcome": "verified", "at": "src/app/cart/cart-page.ts:14" },
    { "kind": "intent.invokes", "element": "order-calls-order", "outcome": "verified" },
    { "kind": "property.bindable", "element": "cart-line-quantity", "outcome": "verified", "actual": "true" },
    { "kind": "property.bindable", "element": "cart-line-label", "outcome": "verified", "expected": "false" },
    { "kind": "property.route", "element": "order-page-id", "outcome": "verified", "actual": "true" },
    { "kind": "property.query", "element": "order-page-tab", "outcome": "verified", "actual": "true" },
    { "kind": "property.query", "element": "order-page-id", "outcome": "verified", "expected": "false" },
    { "kind": "proxy.verb", "element": "get-orders-resource", "outcome": "verified", "actual": "GET" },
    { "kind": "proxy.route", "element": "get-orders-resource", "outcome": "verified" },
    { "kind": "proxy.route", "element": "get-order", "outcome": "verified" },
    { "kind": "proxy.route", "element": "photon-search", "outcome": "verified" },
    { "kind": "proxy.baseUrl", "element": "photon-api", "outcome": "verified", "actual": "https://photon.example.com" },
    { "kind": "operation.returns", "element": "get-order", "outcome": "verified" },
    { "kind": "operation.returns", "element": "get-orders", "outcome": "verified" },
    { "kind": "enum.literals", "element": "order-status-enum", "outcome": "verified" },
    { "kind": "enum.literals", "element": "role", "outcome": "verified" },
    { "kind": "member.exists", "element": "coupon-check-message", "outcome": "verified" },
    { "kind": "member.type", "element": "coupon-check-message", "outcome": "verified" },
    { "kind": "member.type", "element": "order-lang", "outcome": "verified" },
    { "kind": "security", "element": "cart-page", "outcome": "verified", "expected": "None" }
  ],
  "findings": [
    { "rule": "claim/component.kind", "count": 0 },
    { "rule": "claim/intent.navigates", "count": 0 },
    { "rule": "claim/intent.invokes", "count": 0 },
    { "rule": "scope/unread", "count": 0 }
  ]
}
```

## angular-planted-breaks

The same app with a break in each reading: the footer's tag is gone from `app.html`, the cart links to `/order/...`, the dialog is no longer opened, `quantity` is a one-way `input()`, the proxy asks `/api/order`, and the Photon base URL is another host. Each is one finding of its kind.

```json case
{ "phase": "later", "base": "angular-standard-designer", "kinds": ["intent.uses", "intent.navigates", "intent.opens", "property.bindable", "proxy.route", "proxy.baseUrl"], "requirements": ["R1", "R14", "R38"], "packs": ["intent.core", "intent.ui"], "language": "typescript" }
```

```html file src/app/app.html
<main>
  <router-outlet />
</main>
```

```html file src/app/cart/cart-page.html
<h1>Cart</h1>
@for (line of store.lines(); track line.id) {
  <app-cart-line [label]="line.name" [quantity]="line.quantity" />
}
@if (orders.value(); as list) {
  @for (order of list; track order.id) {
    <a [routerLink]="['/order', order.id]">{{ order.id }}</a>
  }
}
```

```typescript file src/app/cart/cart-page.ts
import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CartLine } from './cart-line';
import { CartStore } from '../cart.store';
import { OrderApi } from '../order-api';

@Component({ selector: 'app-cart-page', imports: [CartLine, RouterLink], templateUrl: './cart-page.html' })
export class CartPage {
    private readonly orderApi = inject(OrderApi);
    protected readonly store = inject(CartStore);
    protected readonly orders = this.orderApi.getOrdersResource();
}
```

```typescript file src/app/cart/cart-line.ts
import { Component, input } from '@angular/core';

@Component({ selector: 'app-cart-line', template: `<span>{{ label() }}</span>` })
export class CartLine {
    readonly label = input.required<string>();
    readonly quantity = input(1);
}
```

```typescript file src/app/order-api.ts
import { Injectable, inject } from '@angular/core';
import { HttpClient, httpResource } from '@angular/common/http';
import { Observable } from 'rxjs';
import { Order } from './order.models';

@Injectable({ providedIn: 'root' })
export class OrderApi {
    private readonly http = inject(HttpClient);

    getOrdersResource() {
        return httpResource<Order[]>(() => '/api/order');
    }

    getOrders<T = Order>(): Observable<T[]> {
        return this.http.get<T[]>('/api/orders/all');
    }

    getOrder(id: string): Observable<Order> {
        return this.http.get<Order>(`/api/orders/${id}`);
    }
}
```

```typescript file src/app/photon-api.ts
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

@Injectable({ providedIn: 'root' })
export class PhotonApi {
    private readonly http = inject(HttpClient);
    private readonly baseUrl = 'https://maps.example.org';

    search(q: string): Observable<unknown> {
        return this.http.get(this.baseUrl + '/api', { params: { q } });
    }
}
```

```json expect
{
  "claims": [
    { "kind": "intent.uses", "element": "app-footer", "outcome": "contradicted" },
    { "kind": "intent.navigates", "element": "cart-orders", "outcome": "contradicted" },
    { "kind": "intent.opens", "element": "cart-confirm", "outcome": "contradicted" },
    { "kind": "property.bindable", "element": "cart-line-quantity", "outcome": "contradicted", "actual": "false" },
    { "kind": "proxy.route", "element": "get-orders-resource", "outcome": "contradicted" },
    { "kind": "proxy.baseUrl", "element": "photon-api", "outcome": "contradicted", "actual": "https://maps.example.org" }
  ],
  "findings": [
    { "rule": "claim/intent.uses", "severity": "error", "subject": "app-footer" },
    { "rule": "claim/intent.navigates", "severity": "error", "subject": "cart-orders" },
    { "rule": "claim/intent.opens", "severity": "error", "subject": "cart-confirm" },
    { "rule": "claim/property.bindable", "severity": "error", "subject": "cart-line-quantity" },
    { "rule": "claim/proxy.route", "severity": "error", "subject": "get-orders-resource" },
    { "rule": "claim/proxy.baseUrl", "severity": "error", "subject": "photon-api" }
  ]
}
```

## react-router-5-switch-and-route-wrappers

react-router 5 as an adopted application writes it. A `<Switch>` of routes renders the page its routes match where it is written, as v6's `<Outlet />` does, so the outermost component it is rendered in, `App`, the root no component renders, is the Layout. A route wrapper, a component rendering `<Route {...rest} ... />` (`PrivateRoute`), hands its props to a `<Route>`, so `<PrivateRoute path component>` mounts a page at its path, an array of paths at each. A `<Route component>` with no path in a `<Switch>` is the page shown where no route before it matches. Whether the wrapper secures what it mounts is the code's own condition, which no stock reader reads.

```json case
{ "phase": 6, "kinds": ["component.kind", "page.route"], "requirements": ["R2", "R38"], "packs": ["intent.core", "intent.ui"], "language": "typescript" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "client", "name": "client-app", "type": "User Interface Package",
        "elements": [
          { "id": "app", "type": "Layout", "name": "App" },
          { "id": "home-page", "type": "Page", "name": "HomePage", "stereotypes": { "Page": { "Route": "" } } },
          { "id": "order-list", "type": "Page", "name": "OrderList", "stereotypes": { "Page": { "Route": "orders" } } },
          { "id": "order-form", "type": "Page", "name": "OrderForm", "stereotypes": { "Page": { "Route": "createOrder, manage/{id}" } } },
          { "id": "not-found", "type": "Page", "name": "NotFound" }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "client-app", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```tsx file src/index.tsx
import React from 'react';
import ReactDOM from 'react-dom';
import { BrowserRouter } from 'react-router-dom';
import App from './app/App';

ReactDOM.render(<BrowserRouter><App /></BrowserRouter>, document.getElementById('root'));
```

```tsx file src/app/App.tsx
import React, { Fragment } from 'react';
import { Route, Switch } from 'react-router-dom';
import HomePage from '../features/HomePage';
import OrderList from '../features/OrderList';
import OrderForm from '../features/OrderForm';
import NotFound from './NotFound';
import PrivateRoute from './PrivateRoute';

const App: React.FC = () => {
    return (
        <Fragment>
            <Route exact path='/' component={HomePage} />
            <Route
                path={'/(.+)'}
                render={() => (
                    <Switch>
                        <PrivateRoute exact path='/orders' component={OrderList} />
                        <PrivateRoute path={['/createOrder', '/manage/:id']} component={OrderForm} />
                        <Route component={NotFound} />
                    </Switch>
                )}
            />
        </Fragment>
    );
};

export default App;
```

```tsx file src/app/PrivateRoute.tsx
import React from 'react';
import { Redirect, Route, RouteProps } from 'react-router-dom';

interface IProps extends RouteProps {
    component: React.ComponentType<any>;
}

const PrivateRoute: React.FC<IProps> = ({ component: Component, ...rest }) => {
    const isLoggedIn = !!window.localStorage.getItem('jwt');
    return <Route {...rest} render={(props) => (isLoggedIn ? <Component {...props} /> : <Redirect to='/' />)} />;
};

export default PrivateRoute;
```

```tsx file src/app/NotFound.tsx
import React from 'react';

const NotFound: React.FC = () => <h1>Not found</h1>;

export default NotFound;
```

```tsx file src/features/HomePage.tsx
import React from 'react';

const HomePage: React.FC = () => <h1>Home</h1>;

export default HomePage;
```

```tsx file src/features/OrderList.tsx
import React from 'react';

const OrderList: React.FC = () => <ul />;

export default OrderList;
```

```tsx file src/features/OrderForm.tsx
import React from 'react';

const OrderForm: React.FC = () => <form />;

export default OrderForm;
```

```json expect
{
  "claims": [
    { "kind": "component.kind", "element": "app", "outcome": "verified", "expected": "Layout", "actual": "Layout", "at": "src/app/App.tsx:16" },
    { "kind": "component.kind", "element": "home-page", "outcome": "verified", "actual": "Page", "at": "src/app/App.tsx:12" },
    { "kind": "component.kind", "element": "order-list", "outcome": "verified", "actual": "Page", "at": "src/app/App.tsx:17" },
    { "kind": "component.kind", "element": "order-form", "outcome": "verified", "actual": "Page", "at": "src/app/App.tsx:18" },
    { "kind": "component.kind", "element": "not-found", "outcome": "verified", "actual": "Page", "at": "src/app/App.tsx:19" },
    { "kind": "page.route", "element": "order-list", "outcome": "verified", "actual": "orders" },
    { "kind": "page.route", "element": "order-form", "outcome": "verified", "actual": "createOrder, manage/{id}" }
  ],
  "findings": [
    { "rule": "claim/component.kind", "count": 0 },
    { "rule": "claim/page.route", "count": 0 }
  ]
}
```

## react-router-5-switch-removed

The routes are no longer in a `<Switch>`: nothing hosts them as a layout does, so `App` is a plain component, and the route with no path isn't a catch-all any more, so `NotFound` is no page.

```json case
{ "phase": 6, "base": "react-router-5-switch-and-route-wrappers", "kinds": ["component.kind"], "requirements": ["R14"], "packs": ["intent.core", "intent.ui"], "language": "typescript" }
```

```tsx file src/app/App.tsx
import React, { Fragment } from 'react';
import { Route } from 'react-router-dom';
import HomePage from '../features/HomePage';
import OrderList from '../features/OrderList';
import OrderForm from '../features/OrderForm';
import NotFound from './NotFound';
import PrivateRoute from './PrivateRoute';

const App: React.FC = () => {
    return (
        <Fragment>
            <Route exact path='/' component={HomePage} />
            <Route
                path={'/(.+)'}
                render={() => (
                    <div>
                        <PrivateRoute exact path='/orders' component={OrderList} />
                        <PrivateRoute path={['/createOrder', '/manage/:id']} component={OrderForm} />
                        <Route component={NotFound} />
                    </div>
                )}
            />
        </Fragment>
    );
};

export default App;
```

```json expect
{
  "claims": [
    { "kind": "component.kind", "element": "app", "outcome": "contradicted", "expected": "Layout", "actual": "Component" },
    { "kind": "component.kind", "element": "not-found", "outcome": "contradicted", "expected": "Page", "actual": "Component" },
    { "kind": "component.kind", "element": "order-list", "outcome": "verified", "actual": "Page" }
  ],
  "findings": [
    { "rule": "claim/component.kind", "severity": "error", "subject": "app" },
    { "rule": "claim/component.kind", "severity": "error", "subject": "not-found" }
  ]
}
```

## vue-markdown-components

A Vite app's `unplugin-vue-markdown` compiles Markdown into Vue components, and its config says which: vue-router's file-based routing routes `src/pages`' `.md` files (its `extensions` name `.md`), and `unplugin-vue-components` registers `src/components`' (its `extensions` name `md`). So `about.md` is a page at `/about` and `Notice.md` a component, each read as a `.vue` file is: its script with TypeScript, its Markdown's HTML and components as its template. A `<script setup>` shown in a fenced code block is text, not the page's code. A Markdown file elsewhere is documentation, which no reader claims.

```json case
{ "phase": "later", "kinds": ["component.kind", "page.route", "intent.uses"], "requirements": ["R2", "R38"], "packs": ["intent.core", "intent.ui"], "language": "typescript" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "site", "name": "Site", "type": "User Interface Package",
        "elements": [
          { "id": "pages", "type": "Folder", "name": "pages", "children": [
            { "id": "about-page", "type": "Page", "name": "about", "stereotypes": { "Page": { "Route": "/about" } } }
          ] },
          { "id": "components", "type": "Folder", "name": "components", "children": [
            { "id": "notice", "type": "Component", "name": "Notice" }
          ] }
        ]
      }],
      "associations": [
        { "id": "about-shows-notice", "type": "Composition", "source": { "element": "about-page" }, "target": { "element": "notice" } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "site", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" }, { "Glob": "docs/**", "Scope": "Out", "Reason": "Documentation" } ] } } }]
    }
  }
}
```

```typescript file vite.config.ts
import Vue from '@vitejs/plugin-vue'
import Components from 'unplugin-vue-components/vite'
import Markdown from 'unplugin-vue-markdown/vite'
import { defineConfig } from 'vite'
import VueRouter from 'vue-router/vite'

export default defineConfig({
  plugins: [
    VueRouter({ extensions: ['.vue', '.md'] }),
    Vue({ include: [/\.vue$/, /\.md$/] }),
    Components({ extensions: ['vue', 'md'] }),
    Markdown({}),
  ],
})
```

```markdown file src/pages/about.md
---
title: About
---

<script setup lang="ts">
const year = new Date().getFullYear()
</script>

# About us, since {{ year }}

<Notice />

~~~vue
<script setup>
const shown = 'only as text'
</script>
~~~
```

```markdown file src/components/Notice.md
**Note:** prices include tax.
```

```markdown file docs/guide.md
# How the site is built
```

```json expect
{
  "claims": [
    { "kind": "component.kind", "element": "about-page", "outcome": "verified", "actual": "Page" },
    { "kind": "page.route", "element": "about-page", "outcome": "verified", "expected": "about", "actual": "about" },
    { "kind": "component.kind", "element": "notice", "outcome": "verified", "actual": "Component" },
    { "kind": "intent.uses", "element": "about-shows-notice", "outcome": "verified", "at": "src/pages/about.md:11" }
  ],
  "findings": [
    { "rule": "scope/unread", "count": 0 },
    { "rule": "claim/component.kind", "count": 0 }
  ]
}
```

## angularjs-standard-designer

The standard User Interface designer read against an AngularJS (1.x) front end written in TypeScript namespaces by the stock AngularJS reader (`intent.angularjs`). An `angular.module(...)` registers `shopFooter` with `.component(...)` and `cartLine` with `.directive(...)`, each a component of its registered name whose bindings are its members (`quantity: "="` two-way, so `[Bindable]`; `label: "@"` the attribute's text). Their templates, and the states', are the `.html` files their `templateUrl`s name, which AngularJS claims file by file and resolves from the web root as the browser does; `cartLine`'s is inline. A tag a registration's name matches as AngularJS normalizes it (`<cart-line>`) renders it. ui-router's `$stateProvider.state(...)` calls are the pages: `shell` is abstract with child states and a `ui-view`, so its controller is a Layout; `shell.cart`'s definition comes from `CartPage.state()`, so `CartPage` is its page; `shell.order`'s URL `/orders/{id:int}?tab` declares a route parameter and a query parameter the router gives `OrderPage` without a member of its own; and `shell.order.notes`'s URL `notes/` is appended to its parent's as written, so `OrderNotesPage` is at `/orders/{id}notes`. A `ui-sref` and `$state.go` name a state, an `href="#!/orders/{{ line.id }}"` its path. The class `$uibModal.open` names as its controller is a Dialog. Security has no standard AngularJS reading: `None` holds from silence.

```json case
{ "phase": "later", "kinds": ["component.kind", "page.route", "intent.uses", "intent.target", "intent.navigates", "intent.invokes", "intent.opens", "property.bindable", "property.route", "property.query", "member.exists", "security"], "requirements": ["R2", "R38"], "packs": ["intent.core", "intent.ui"], "language": "typescript" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "shop", "name": "Shop", "type": "User Interface Package",
        "elements": [
          { "id": "shell", "type": "Layout", "name": "ShellController" },
          { "id": "footer", "type": "Component", "name": "shopFooter" },
          { "id": "cart-page", "type": "Page", "name": "CartPage", "stereotypes": { "Page": { "Route": "/cart" } } },
          { "id": "cart-line", "type": "Component", "name": "cartLine", "children": [
            { "id": "cart-line-label", "type": "Property", "name": "label", "typeRef": { "type": "string" } },
            { "id": "cart-line-quantity", "type": "Property", "name": "quantity", "typeRef": { "type": "int" }, "stereotypes": { "Bindable": {} } }
          ] },
          { "id": "order-page", "type": "Page", "name": "OrderPage", "stereotypes": { "Page": { "Route": "/orders/{id}" } }, "children": [
            { "id": "order-page-id", "type": "Property", "name": "id", "typeRef": { "type": "string" }, "stereotypes": { "Route Parameter": {} } },
            { "id": "order-page-tab", "type": "Property", "name": "tab", "typeRef": { "type": "string", "nullable": true }, "stereotypes": { "Query Parameter": {} } }
          ] },
          { "id": "order-notes-page", "type": "Page", "name": "OrderNotesPage", "stereotypes": { "Page": { "Route": "/orders/{id}notes" } } },
          { "id": "confirm-dialog", "type": "Dialog", "name": "ConfirmDialog" },
          { "id": "order-api", "type": "Proxy", "name": "OrderApi", "stereotypes": { "Implementation": { "Path": "src/app/order-api.ts" } }, "children": [
            { "id": "get-orders", "type": "Proxy Operation", "name": "getOrders", "stereotypes": { "HTTP Request": { "Verb": "GET", "Route": "api/orders" } } },
            { "id": "get-order", "type": "Proxy Operation", "name": "getOrder", "stereotypes": { "HTTP Request": { "Verb": "GET", "Route": "api/orders/{id}" } }, "children": [
              { "id": "get-order-id", "type": "Parameter", "name": "id", "typeRef": { "type": "int" } }
            ] }
          ] }
        ]
      }],
      "associations": [
        { "id": "shell-footer", "type": "Composition", "source": { "element": "shell" }, "target": { "element": "footer" } },
        { "id": "footer-cart", "type": "Navigation", "source": { "element": "footer" }, "target": { "element": "cart-page" } },
        { "id": "cart-lines", "type": "Composition", "source": { "element": "cart-page" }, "target": { "element": "cart-line" } },
        { "id": "cart-orders", "type": "Navigation", "source": { "element": "cart-page" }, "target": { "element": "order-page" } },
        { "id": "cart-confirm", "type": "Show Dialog", "source": { "element": "cart-page" }, "target": { "element": "confirm-dialog" } },
        { "id": "cart-calls-orders", "type": "Call Service Operation Action", "source": { "element": "cart-page" }, "target": { "element": "get-orders" } },
        { "id": "order-calls-order", "type": "Call Service Operation Action", "source": { "element": "order-page" }, "target": { "element": "get-order" } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "shop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```typescript file src/app/app.ts
namespace Shop {
    angular.module("shop", ["ui.router", "ui.bootstrap"])
        .config(["$stateProvider", ($stateProvider: ng.ui.IStateProvider) => {
            $stateProvider
                .state("shell", { abstract: true, templateUrl: "app/shell/shell.html", controller: ShellController })
                .state("shell.cart", CartPage.state())
                .state("shell.order", { url: "/orders/{id:int}?tab", templateUrl: "app/orders/order-page.html", controller: OrderPage })
                .state("shell.order.notes", { url: "notes/", template: "<p>Notes</p>", controller: OrderNotesPage });
        }]);
}
```

```typescript file src/app/orders/order-notes-page.ts
namespace Shop {
    export class OrderNotesPage {}
}
```

```typescript file src/app/shell/shell-controller.ts
namespace Shop {
    export class ShellController {
        readonly year = new Date().getFullYear();
    }
}
```

```html file src/app/shell/shell.html
<main><div ui-view></div></main>
<shop-footer></shop-footer>
```

```typescript file src/app/footer/footer.ts
namespace Shop {
    angular.module("shop").component("shopFooter", {
        templateUrl: "app/footer/footer.html",
    });
}
```

```html file src/app/footer/footer.html
<footer><a ui-sref="shell.cart">Cart</a></footer>
```

```typescript file src/app/cart/cart-page.ts
namespace Shop {
    export class CartPage {
        static state = () => <ng.ui.IState>{
            url: "/cart",
            templateUrl: "app/cart/cart-page.html",
        };

        static $inject = ["$state", "$uibModal", "OrderApi"];

        constructor(private readonly $state: ng.ui.IStateService, private readonly $uibModal: ng.ui.bootstrap.IModalService, private readonly orderApi: OrderApi) {}

        lines: { id: number; name: string; quantity: number }[] = [];

        clear(): void {
            this.$uibModal.open({ templateUrl: "app/confirm/confirm-dialog.html", controller: ConfirmDialog });
        }

        show(id: number): void {
            this.$state.go("shell.order", { id });
        }

        load(): void {
            this.orderApi.getOrders();
        }
    }
}
```

```html file src/app/cart/cart-page.html
<h1>Cart</h1>
<cart-line ng-repeat="line in vm.lines" label="{{ line.name }}" quantity="line.quantity"></cart-line>
<a ng-repeat="line in vm.lines" href="#!/orders/{{ line.id }}">Order {{ line.id }}</a>
<button ng-click="vm.clear()">Clear</button>
```

```typescript file src/app/cart/cart-line.ts
namespace Shop {
    angular.module("shop").directive("cartLine", [
        function (): ng.IDirective {
            return {
                restrict: "E",
                scope: { label: "@", quantity: "=" },
                template: "<span>{{ label }}</span><input type='number' ng-model='quantity' />",
            };
        }
    ]);
}
```

```typescript file src/app/orders/order-page.ts
namespace Shop {
    export class OrderPage {
        static $inject = ["$stateParams", "OrderApi"];

        constructor(private readonly $stateParams: { id: number; tab?: string }, private readonly api: OrderApi) {}

        load() {
            return this.api.getOrder(this.$stateParams.id);
        }
    }
}
```

```html file src/app/orders/order-page.html
<h1>Order</h1>
```

```typescript file src/app/confirm/confirm-dialog.ts
namespace Shop {
    export class ConfirmDialog {
        static $inject = ["$uibModalInstance"];

        constructor(private readonly $uibModalInstance: ng.ui.bootstrap.IModalInstanceService) {}

        ok(): void {
            this.$uibModalInstance.close(true);
        }
    }
}
```

```html file src/app/confirm/confirm-dialog.html
<p>Sure?</p>
<button ng-click="vm.ok()">OK</button>
```

```typescript file src/app/order-api.ts
namespace Shop {
    export class OrderApi {
        static $inject = ["$http"];

        constructor(private readonly $http: ng.IHttpService) {}

        getOrders() {
            return this.$http.get("/api/orders");
        }

        getOrder(id: number) {
            return this.$http.get(`/api/orders/${id}`);
        }
    }

    angular.module("shop").service("OrderApi", OrderApi);
}
```

```json expect
{
  "claims": [
    { "kind": "component.kind", "element": "shell", "outcome": "verified", "expected": "Layout", "actual": "Layout" },
    { "kind": "component.kind", "element": "cart-page", "outcome": "verified", "expected": "Page", "actual": "Page" },
    { "kind": "component.kind", "element": "order-page", "outcome": "verified", "expected": "Page", "actual": "Page" },
    { "kind": "component.kind", "element": "confirm-dialog", "outcome": "verified", "expected": "Dialog", "actual": "Dialog" },
    { "kind": "component.kind", "element": "cart-line", "outcome": "verified", "expected": "Component" },
    { "kind": "component.kind", "element": "footer", "outcome": "verified", "expected": "Component" },
    { "kind": "page.route", "element": "cart-page", "outcome": "verified", "actual": "cart" },
    { "kind": "page.route", "element": "order-page", "outcome": "verified", "actual": "orders/{id}" },
    { "kind": "page.route", "element": "order-notes-page", "outcome": "verified", "actual": "orders/{id}notes" },
    { "kind": "intent.uses", "element": "shell-footer", "outcome": "verified", "at": "src/app/shell/shell.html:2" },
    { "kind": "intent.target", "element": "cart-lines", "outcome": "verified" },
    { "kind": "intent.navigates", "element": "footer-cart", "outcome": "verified", "at": "src/app/footer/footer.html:1" },
    { "kind": "intent.navigates", "element": "cart-orders", "outcome": "verified" },
    { "kind": "intent.opens", "element": "cart-confirm", "outcome": "verified", "at": "src/app/cart/cart-page.ts:15" },
    { "kind": "intent.invokes", "element": "cart-calls-orders", "outcome": "verified" },
    { "kind": "intent.invokes", "element": "order-calls-order", "outcome": "verified" },
    { "kind": "property.bindable", "element": "cart-line-quantity", "outcome": "verified", "actual": "true" },
    { "kind": "property.bindable", "element": "cart-line-label", "outcome": "verified", "expected": "false" },
    { "kind": "member.exists", "element": "order-page-id", "outcome": "verified" },
    { "kind": "property.route", "element": "order-page-id", "outcome": "verified", "actual": "true" },
    { "kind": "property.query", "element": "order-page-tab", "outcome": "verified", "actual": "true" },
    { "kind": "property.query", "element": "order-page-id", "outcome": "verified", "expected": "false" },
    { "kind": "security", "element": "cart-page", "outcome": "verified", "expected": "None" }
  ],
  "findings": [
    { "rule": "claim/component.kind", "count": 0 },
    { "rule": "claim/intent.uses", "count": 0 },
    { "rule": "claim/intent.navigates", "count": 0 },
    { "rule": "claim/intent.invokes", "count": 0 },
    { "rule": "claim/intent.opens", "count": 0 },
    { "rule": "scope/unread", "count": 0 }
  ]
}
```

## angularjs-injection-bindings-and-inline-registrations

Standard AngularJS an adoption of an Electron client met, each read as AngularJS reads it. AngularJS injects services by name: `TabsPage`'s constructor takes `NotifierService` and keeps nothing of it, and its `static $inject` names `clipboard`, the name `ClipboardService` is registered under, for a parameter typed `any`; the `reports` state's `resolve` takes `ReportService` through an injection array, for its page `ReportsPage`, whose own code never names it. Each is a Uses of the injected service. `AutoFocusDirective` is the class a directive's factory makes, applied as an attribute, `<input auto-focus>`, so `TabsPage` uses the Behaviour the model states it as. `.service("ElectronIpcRenderer", () => ...)` and `.filter("fileSize", () => ...)` register inline functions, each declaring the element its name is. `tabStrip`'s `onClose: "&"` binding is the event a parent binds a handler to: its Event Emitter `Close`. And ui-router joins the child state's URL `changes-review` onto `/tabs/{tabId}` as written, `/tabs/{tabId}changes-review`, which still has `tabId`, so the router always gives `ChangesReviewPage` its `tabId`: not nullable.

```json case
{ "phase": "later", "kinds": ["intent.uses", "type.exists", "member.exists", "member.nullable"], "requirements": ["R2", "R38"], "packs": ["intent.core", "intent.ui"], "language": "typescript" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "client", "name": "Client", "type": "User Interface Package",
        "elements": [
          { "id": "tabs-page", "type": "Page", "name": "TabsPage", "stereotypes": { "Page": { "Route": "/tabs/{tabId}" } } },
          { "id": "changes-page", "type": "Page", "name": "ChangesReviewPage", "stereotypes": { "Page": { "Route": "/tabs/{tabId}changes-review" } }, "children": [
            { "id": "changes-page-tab-id", "type": "Property", "name": "tabId", "typeRef": { "type": "string" }, "stereotypes": { "Route Parameter": {} } }
          ] },
          { "id": "reports-page", "type": "Page", "name": "ReportsPage", "stereotypes": { "Page": { "Route": "/reports" } } },
          { "id": "tab-strip", "type": "Component", "name": "tabStrip", "children": [
            { "id": "tab-strip-close", "type": "Event Emitter", "name": "Close" }
          ] },
          { "id": "notifier", "type": "UI Service", "name": "NotifierService" },
          { "id": "clipboard", "type": "UI Service", "name": "ClipboardService" },
          { "id": "report-service", "type": "UI Service", "name": "ReportService" },
          { "id": "ipc", "type": "UI Service", "name": "ElectronIpcRenderer" },
          { "id": "file-size", "type": "Utility", "name": "fileSize" },
          { "id": "auto-focus", "type": "Behaviour", "name": "AutoFocusDirective" }
        ]
      }],
      "associations": [
        { "id": "tabs-notifier", "type": "Uses", "source": { "element": "tabs-page" }, "target": { "element": "notifier" } },
        { "id": "tabs-clipboard", "type": "Uses", "source": { "element": "tabs-page" }, "target": { "element": "clipboard" } },
        { "id": "tabs-auto-focus", "type": "Uses", "source": { "element": "tabs-page" }, "target": { "element": "auto-focus" } },
        { "id": "reports-report-service", "type": "Uses", "source": { "element": "reports-page" }, "target": { "element": "report-service" } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "client", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```typescript file src/app/app.ts
namespace Client {
    angular.module("client", ["ui.router"])
        .config(["$stateProvider", ($stateProvider: ng.ui.IStateProvider) => {
            $stateProvider
                .state("tabs", { url: "/tabs/{tabId}", templateUrl: "app/tabs/tabs-page.html", controller: TabsPage })
                .state("tabs.changes", { url: "changes-review", template: "<p>Changes</p>", controller: ChangesReviewPage })
                .state("reports", {
                    url: "/reports",
                    template: "<p>Reports</p>",
                    controller: ReportsPage,
                    resolve: { summary: ["ReportService", (reports: ReportService) => reports.summary()] }
                });
        }]);
}
```

```typescript file src/app/tabs/tabs-page.ts
namespace Client {
    export class TabsPage {
        static $inject = ["NotifierService", "clipboard"];

        constructor(notifier: NotifierService, clipboard: any) {}
    }
}
```

```html file src/app/tabs/tabs-page.html
<tab-strip on-close="vm.closed()"></tab-strip>
<input type="text" auto-focus />
```

```typescript file src/app/tabs/changes-review-page.ts
namespace Client {
    export class ChangesReviewPage {
        static $inject = ["$stateParams"];

        constructor(private readonly $stateParams: { tabId: string }) {}
    }
}
```

```typescript file src/app/reports/reports-page.ts
namespace Client {
    export class ReportsPage {
        static $inject = ["summary"];

        constructor(readonly summary: string) {}
    }
}
```

```typescript file src/app/tabs/tab-strip.ts
namespace Client {
    angular.module("client").component("tabStrip", {
        bindings: { onClose: "&" },
        template: "<button ng-click='$ctrl.onClose()'>x</button>",
    });
}
```

```typescript file src/app/services/notifier-service.ts
namespace Client {
    export class NotifierService {
        notify(text: string): void {}
    }

    angular.module("client").service("NotifierService", NotifierService);
}
```

```typescript file src/app/services/clipboard-service.ts
namespace Client {
    export class ClipboardService {
        copy(text: string): void {}
    }

    angular.module("client").service("clipboard", ClipboardService);
}
```

```typescript file src/app/services/report-service.ts
namespace Client {
    export class ReportService {
        summary(): string {
            return "";
        }
    }

    angular.module("client").service("ReportService", ReportService);
}
```

```typescript file src/app/services/registrations.ts
namespace Client {
    angular.module("client")
        .service("ElectronIpcRenderer", () => ({ send: (channel: string) => {} }))
        .filter("fileSize", () => (bytes: number) => `${bytes} B`);
}
```

```typescript file src/app/directives/auto-focus.ts
namespace Client {
    export class AutoFocusDirective implements ng.IDirective {
        restrict = "A";

        link(scope: ng.IScope, element: ng.IAugmentedJQuery): void {
            element[0].focus();
        }
    }

    angular.module("client").directive("autoFocus", () => new AutoFocusDirective());
}
```

```json expect
{
  "claims": [
    { "kind": "intent.uses", "element": "tabs-notifier", "outcome": "verified", "at": "src/app/tabs/tabs-page.ts:5" },
    { "kind": "intent.uses", "element": "tabs-clipboard", "outcome": "verified", "at": "src/app/tabs/tabs-page.ts:5" },
    { "kind": "intent.uses", "element": "tabs-auto-focus", "outcome": "verified", "at": "src/app/tabs/tabs-page.html:2" },
    { "kind": "intent.uses", "element": "reports-report-service", "outcome": "verified" },
    { "kind": "type.exists", "element": "ipc", "outcome": "verified", "at": "src/app/services/registrations.ts:2" },
    { "kind": "type.exists", "element": "file-size", "outcome": "verified", "at": "src/app/services/registrations.ts:2" },
    { "kind": "member.exists", "element": "tab-strip-close", "outcome": "verified", "at": "src/app/tabs/tab-strip.ts:3" },
    { "kind": "member.nullable", "element": "changes-page-tab-id", "outcome": "verified", "expected": "false" }
  ],
  "findings": [
    { "rule": "claim/intent.uses", "count": 0 },
    { "rule": "claim/type.exists", "count": 0 },
    { "rule": "claim/member.exists", "count": 0 },
    { "rule": "claim/member.nullable", "count": 0 }
  ]
}
```

## angularjs-uses-of-plain-classes-and-directive-classes

What a TypeScript class uses where no import names it, as code written in namespaces is: `HistoryViewModel`, a class AngularJS doesn't register, takes the icon service in its constructor, written `Client.IconService`, and creates a `HistoryNode`; `PopoverHost` names `ElectronIpcRenderer`, an inline registration, in its `static $inject`, which the injector reads; and `ComposerDirective`, the class the `composer` directive's definition is, renders the template its `templateUrl` names, where `<div row-fit>` applies the `rowFit` attribute directive. Each is a Uses of the element the model states.

```json case
{ "phase": "later", "kinds": ["intent.uses"], "requirements": ["R2", "R38"], "packs": ["intent.core", "intent.ui"], "language": "typescript" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "client", "name": "Client", "type": "User Interface Package",
        "elements": [
          { "id": "history", "type": "View Model", "name": "HistoryViewModel" },
          { "id": "history-node", "type": "View Model", "name": "HistoryNode" },
          { "id": "icons", "type": "UI Service", "name": "IconService" },
          { "id": "popover-host", "type": "UI Service", "name": "PopoverHost" },
          { "id": "ipc", "type": "UI Service", "name": "ElectronIpcRenderer" },
          { "id": "composer", "type": "View Model", "name": "ComposerDirective" },
          { "id": "row-fit", "type": "Behaviour", "name": "rowFit" }
        ]
      }],
      "associations": [
        { "id": "history-icons", "type": "Uses", "source": { "element": "history" }, "target": { "element": "icons" } },
        { "id": "history-node-used", "type": "Uses", "source": { "element": "history" }, "target": { "element": "history-node" } },
        { "id": "popover-ipc", "type": "Uses", "source": { "element": "popover-host" }, "target": { "element": "ipc" } },
        { "id": "composer-row-fit", "type": "Uses", "source": { "element": "composer" }, "target": { "element": "row-fit" } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "client", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```typescript file src/app/history/history-view-model.ts
namespace Client {
    export class HistoryNode {
        constructor(readonly label: string) {}
    }

    export class HistoryViewModel {
        nodes: HistoryNode[] = [];

        constructor(private readonly icons: Client.IconService) {}

        load(labels: string[]): void {
            this.nodes = labels.map(x => new HistoryNode(x));
        }
    }
}
```

```typescript file src/app/services/icon-service.ts
namespace Client {
    export class IconService {
        iconOf(path: string): string {
            return path;
        }
    }

    angular.module("client").service("IconService", IconService);
}
```

```typescript file src/app/services/registrations.ts
namespace Client {
    angular.module("client").service("ElectronIpcRenderer", () => ({ send: (channel: string) => {} }));
}
```

```typescript file src/app/popover/popover-host.ts
namespace Client {
    export class PopoverHost {
        static $inject = ["ElectronIpcRenderer"];

        constructor(private readonly ipc: any) {}

        show(): void {
            this.ipc.send("popover");
        }
    }
}
```

```typescript file src/app/composer/composer-directive.ts
namespace Client {
    export class ComposerDirective implements ng.IDirective {
        restrict = "E";
        templateUrl = "app/composer/composer.html";
    }

    export class RowFitDirective implements ng.IDirective {
        restrict = "A";

        link(scope: ng.IScope, element: ng.IAugmentedJQuery): void {}
    }

    angular.module("client")
        .directive("composer", () => new ComposerDirective())
        .directive("rowFit", () => new RowFitDirective());
}
```

```html file src/app/composer/composer.html
<div class="composer">
    <div row-fit></div>
</div>
```

```json expect
{
  "claims": [
    { "kind": "intent.uses", "element": "history-icons", "outcome": "verified", "at": "src/app/history/history-view-model.ts:9" },
    { "kind": "intent.uses", "element": "history-node-used", "outcome": "verified", "at": "src/app/history/history-view-model.ts:12" },
    { "kind": "intent.uses", "element": "popover-ipc", "outcome": "verified", "at": "src/app/popover/popover-host.ts:3" },
    { "kind": "intent.uses", "element": "composer-row-fit", "outcome": "verified", "at": "src/app/composer/composer.html:2" }
  ],
  "findings": [
    { "rule": "claim/intent.uses", "count": 0 }
  ]
}
```

## angularjs-state-of-a-class-another-shares-the-name-of

Two classes are called `PopoverHost`: the renderer's, in `namespace Client`, whose static `state()` gives the `popover-host` state, and an Electron main process's module class of the same name, read first. `PopoverHost.state()` calls a member only the renderer's has, so that one is the page, at `/popover-host`.

```json case
{ "phase": "later", "kinds": ["component.kind", "page.route"], "requirements": ["R2", "R38"], "packs": ["intent.core", "intent.ui"], "language": "typescript" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "client", "name": "Client", "type": "User Interface Package",
        "elements": [
          { "id": "popover-host", "type": "Page", "name": "PopoverHost", "stereotypes": { "Page": { "Route": "/popover-host" }, "Implementation": { "Path": "src/wwwroot/app/popover-host/popover-host.ts" } } }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "client", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```typescript file src/main/popover-host.ts
export class PopoverHost {
    open(state: string): void {}
}
```

```typescript file src/wwwroot/app/popover-host/popover-host.ts
namespace Client {
    export class PopoverHost {
        static state = (): ng.ui.IState => ({
            url: "/popover-host",
            template: `<div class="popover-host"></div>`,
        } as ng.ui.IState);
    }
}
```

```typescript file src/wwwroot/app/app.ts
namespace Client {
    angular.module("client", ["ui.router"])
        .config(["$stateProvider", ($stateProvider: ng.ui.IStateProvider) => {
            $stateProvider.state("popover-host", PopoverHost.state());
        }]);
}
```

```json expect
{
  "claims": [
    { "kind": "component.kind", "element": "popover-host", "outcome": "verified" },
    { "kind": "page.route", "element": "popover-host", "outcome": "verified" }
  ]
}
```

## angularjs-registrations-naming-their-function

AngularJS takes a registration's function by its name as well as inline: `.filter("codeBreaks", codeBreaks)` names a constant holding the filter's factory, and `.filter("stripHtml", ["$showdown", stripHtmlFilter])` names a function declared further down an immediately invoked function, through an injection array. Each declares the element its name is, as an inline function does.

```json case
{ "phase": "later", "kinds": ["type.exists"], "requirements": ["R2", "R38"], "packs": ["intent.core", "intent.ui"], "language": "typescript" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "client", "name": "Client", "type": "User Interface Package",
        "elements": [
          { "id": "code-breaks", "type": "Utility", "name": "codeBreaks" },
          { "id": "strip-html", "type": "Utility", "name": "stripHtml" }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "client", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```typescript file src/app/filters/path-filters.ts
namespace Client {
    const codeBreaks: ng.Injectable<ng.FilterFactory> = () => (html: string): string => html.replace(/\//g, "/<wbr>");

    angular.module("client").filter("codeBreaks", codeBreaks);
}
```

```typescript file src/app/filters/ng-showdown.ts
(function () {
    angular.module("showdown", ["ngSanitize"])
        .filter("stripHtml", ["$showdown", stripHtmlFilter]);

    function stripHtmlFilter($showdown: any) {
        return (text: string): string => text.replace(/<[^>]+>/g, "");
    }
})();
```

```json expect
{
  "claims": [
    { "kind": "type.exists", "element": "code-breaks", "outcome": "verified", "at": "src/app/filters/path-filters.ts:4" },
    { "kind": "type.exists", "element": "strip-html", "outcome": "verified", "at": "src/app/filters/ng-showdown.ts:2" }
  ],
  "findings": [
    { "rule": "claim/type.exists", "count": 0 }
  ]
}
```

## angularjs-uses-in-inline-templates-links-and-initializers

What AngularJS code uses where it says so outside its template's own markup and its methods: `board`'s template writes `row.html` inline, in a `<script type="text/ng-template">` its `ng-include` renders, where `<reminder-chip>` renders `reminderChip` and `<div row-fit>` applies `rowFit`; the `docZoom` attribute directive's `link` creates the `ZoomHelper` it uses; `ChatModel`'s field `tips = new TipRotation()` makes the rotation it uses; and the `controller` the `ComposerDirective` class defines creates the `StartPage` it shows. Each is a Composition or Uses the model states.

```json case
{ "phase": "later", "kinds": ["intent.uses"], "requirements": ["R2", "R38"], "packs": ["intent.core", "intent.ui"], "language": "typescript" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "client", "name": "Client", "type": "User Interface Package",
        "elements": [
          { "id": "board", "type": "Component", "name": "board" },
          { "id": "reminder-chip", "type": "Component", "name": "reminderChip" },
          { "id": "row-fit", "type": "Behaviour", "name": "rowFit" },
          { "id": "doc-zoom", "type": "Behaviour", "name": "docZoom" },
          { "id": "zoom-helper", "type": "View Model", "name": "ZoomHelper" },
          { "id": "chat-model", "type": "View Model", "name": "ChatModel" },
          { "id": "tip-rotation", "type": "View Model", "name": "TipRotation" },
          { "id": "composer", "type": "View Model", "name": "ComposerDirective" },
          { "id": "start-page", "type": "View Model", "name": "StartPage" }
        ]
      }],
      "associations": [
        { "id": "board-reminder", "type": "Composition", "source": { "element": "board" }, "target": { "element": "reminder-chip" } },
        { "id": "board-row-fit", "type": "Uses", "source": { "element": "board" }, "target": { "element": "row-fit" } },
        { "id": "doc-zoom-helper", "type": "Uses", "source": { "element": "doc-zoom" }, "target": { "element": "zoom-helper" } },
        { "id": "chat-tips", "type": "Uses", "source": { "element": "chat-model" }, "target": { "element": "tip-rotation" } },
        { "id": "composer-start", "type": "Uses", "source": { "element": "composer" }, "target": { "element": "start-page" } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "client", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```typescript file src/app/board/board.ts
namespace Client {
    angular.module("client").component("board", {
        templateUrl: "app/board/board.html",
    });
}
```

```html file src/app/board/board.html
<script type="text/ng-template" id="row.html">
    <div class="row" row-fit>
        <reminder-chip></reminder-chip>
    </div>
</script>
<div ng-include="'row.html'"></div>
```

```typescript file src/app/reminders/reminder-chip.ts
namespace Client {
    angular.module("client").directive("reminderChip", [
        function (): ng.IDirective {
            return {
                restrict: "E",
                template: "<span class=\"chip\"></span>",
            };
        }
    ]);
}
```

```typescript file src/app/board/row-fit.ts
namespace Client {
    angular.module("client").directive("rowFit", [
        function (): ng.IDirective {
            return {
                restrict: "A",
                link: (scope: ng.IScope, element: ng.IAugmentedJQuery) => {},
            };
        }
    ]);
}
```

```typescript file src/app/docs/zoom-helper.ts
namespace Client {
    export class ZoomHelper {
        constructor(readonly element: HTMLElement) {}
    }
}
```

```typescript file src/app/docs/doc-zoom.ts
namespace Client {
    angular.module("client").directive("docZoom", [
        function (): ng.IDirective {
            return {
                restrict: "A",
                link: (scope: any, element: ng.IAugmentedJQuery) => {
                    scope.zoom = new ZoomHelper(element[0]);
                },
            };
        }
    ]);
}
```

```typescript file src/app/chat/chat-model.ts
namespace Client {
    export class TipRotation {
        next(): string {
            return "";
        }
    }

    export class ChatModel {
        readonly tips = new TipRotation();
    }
}
```

```typescript file src/app/composer/start-page.ts
namespace Client {
    export class StartPage {
        constructor(readonly title: string) {}
    }
}
```

```typescript file src/app/composer/composer-directive.ts
namespace Client {
    export class ComposerDirective implements ng.IDirective {
        restrict = "E";
        template = "<div>{{ start.title }}</div>";
        controller = ["$scope", ($scope: any) => {
            $scope.start = new StartPage("Start");
        }];
    }

    angular.module("client").directive("composer", () => new ComposerDirective());
}
```

```json expect
{
  "claims": [
    { "kind": "intent.uses", "element": "board-reminder", "outcome": "verified", "at": "src/app/board/board.html:3" },
    { "kind": "intent.uses", "element": "board-row-fit", "outcome": "verified", "at": "src/app/board/board.html:2" },
    { "kind": "intent.uses", "element": "doc-zoom-helper", "outcome": "verified", "at": "src/app/docs/doc-zoom.ts:7" },
    { "kind": "intent.uses", "element": "chat-tips", "outcome": "verified", "at": "src/app/chat/chat-model.ts:9" },
    { "kind": "intent.uses", "element": "composer-start", "outcome": "verified", "at": "src/app/composer/composer-directive.ts:6" }
  ],
  "findings": [
    { "rule": "claim/intent.uses", "count": 0 }
  ]
}
```

## angularjs-planted-breaks

The same AngularJS app with a break in each reading: the footer's tag is gone from the shell's template, `quantity` is a one-way `<` binding, the cart no longer links to or goes to the order state, nor opens the dialog, and the order state's URL is `/order/...`, which its child state's URL is appended to. Each is a finding of its kind.

```json case
{ "phase": "later", "base": "angularjs-standard-designer", "kinds": ["intent.uses", "intent.navigates", "intent.opens", "property.bindable", "page.route"], "requirements": ["R1", "R14", "R38"], "packs": ["intent.core", "intent.ui"], "language": "typescript" }
```

```typescript file src/app/app.ts
namespace Shop {
    angular.module("shop", ["ui.router", "ui.bootstrap"])
        .config(["$stateProvider", ($stateProvider: ng.ui.IStateProvider) => {
            $stateProvider
                .state("shell", { abstract: true, templateUrl: "app/shell/shell.html", controller: ShellController })
                .state("shell.cart", CartPage.state())
                .state("shell.order", { url: "/order/{id:int}?tab", templateUrl: "app/orders/order-page.html", controller: OrderPage })
                .state("shell.order.notes", { url: "notes/", template: "<p>Notes</p>", controller: OrderNotesPage });
        }]);
}
```

```html file src/app/shell/shell.html
<main><div ui-view></div></main>
```

```typescript file src/app/cart/cart-page.ts
namespace Shop {
    export class CartPage {
        static state = () => <ng.ui.IState>{
            url: "/cart",
            templateUrl: "app/cart/cart-page.html",
        };

        static $inject = ["$state", "OrderApi"];

        constructor(private readonly $state: ng.ui.IStateService, private readonly orderApi: OrderApi) {}

        lines: { id: number; name: string; quantity: number }[] = [];

        load(): void {
            this.orderApi.getOrders();
        }
    }
}
```

```html file src/app/cart/cart-page.html
<h1>Cart</h1>
<cart-line ng-repeat="line in vm.lines" label="{{ line.name }}" quantity="line.quantity"></cart-line>
```

```typescript file src/app/cart/cart-line.ts
namespace Shop {
    angular.module("shop").directive("cartLine", [
        function (): ng.IDirective {
            return {
                restrict: "E",
                scope: { label: "@", quantity: "<" },
                template: "<span>{{ label }}</span>",
            };
        }
    ]);
}
```

```json expect
{
  "claims": [
    { "kind": "intent.uses", "element": "shell-footer", "outcome": "contradicted" },
    { "kind": "intent.navigates", "element": "cart-orders", "outcome": "contradicted" },
    { "kind": "intent.opens", "element": "cart-confirm", "outcome": "contradicted" },
    { "kind": "property.bindable", "element": "cart-line-quantity", "outcome": "contradicted", "actual": "false" },
    { "kind": "page.route", "element": "order-page", "outcome": "contradicted", "actual": "order/{id}" },
    { "kind": "page.route", "element": "order-notes-page", "outcome": "contradicted", "actual": "order/{id}notes" }
  ],
  "findings": [
    { "rule": "claim/intent.uses", "severity": "error", "subject": "shell-footer" },
    { "rule": "claim/intent.navigates", "severity": "error", "subject": "cart-orders" },
    { "rule": "claim/intent.opens", "severity": "error", "subject": "cart-confirm" },
    { "rule": "claim/property.bindable", "severity": "error", "subject": "cart-line-quantity" },
    { "rule": "claim/page.route", "severity": "error", "subject": "order-page" },
    { "rule": "claim/page.route", "severity": "error", "subject": "order-notes-page" }
  ]
}
```

## angularjs-ngroute-javascript

An AngularJS app in plain JavaScript, its module held in a variable (`const app = angular.module(...)`). ngRoute's `$routeProvider.when('/products/:id', ...)` shows the controller the module registers by name (`controller: 'ProductController'`), so that class is a Page whose route parameter is `id`. Angular Material's `$mdDialog.show({ controller: ShareDialog })` opens a Dialog. `highlight` is an attribute directive (`restrict: 'A'`) with no template of its own, so it adds behaviour to the element it is on: a Behaviour, which `<div highlight="yellow">` uses. So are `autoFocus`, whose factory returns its link function (AngularJS's shorthand), `tooltipText`, whose factory is a function declared beside its registration, and `openExternal`, a class through the helper whose `link` is a method. `priceTag` is an element directive whose bindings are its `bindToController`'s. `ratingStars` is a `.component(...)` whose `value` is a one-way `<` binding, not `[Bindable]`, rendered by the partial the page's template includes (`ng-include="'views/partials/reviews.html'"`), which is the page's markup too. A `templateUrl` the code writes for its own window helper names an AngularJS template as well, so that file is read though nothing renders it as a page or dialog, as is one a helper is given (`popoverFor('views/partials/help-popover.html')` returning `{ templateUrl }`) and one ui-bootstrap's `uib-popover-template` names. `stockBadge` is a directive written as a class (`() => new StockBadgeDirective()`), whose fields are its definition, and so is `reviewSummary`, registered through the code's own helper given its class (`DirectiveHelper.factory(ReviewSummaryDirective)`).

```json case
{ "phase": "later", "kinds": ["component.kind", "type.kind", "page.route", "intent.uses", "intent.opens", "property.bindable", "property.route", "member.exists"], "requirements": ["R2", "R38"], "packs": ["intent.core", "intent.ui"], "language": "typescript" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "store", "name": "Store", "type": "User Interface Package",
        "elements": [
          { "id": "product-page", "type": "Page", "name": "ProductController", "stereotypes": { "Page": { "Route": "/products/{id}" } }, "children": [
            { "id": "product-id", "type": "Property", "name": "id", "typeRef": { "type": "string" }, "stereotypes": { "Route Parameter": {} } }
          ] },
          { "id": "share-dialog", "type": "Dialog", "name": "ShareDialog" },
          { "id": "highlight", "type": "Behaviour", "name": "highlight" },
          { "id": "auto-focus", "type": "Behaviour", "name": "autoFocus" },
          { "id": "tooltip-text", "type": "Behaviour", "name": "tooltipText" },
          { "id": "open-external", "type": "Behaviour", "name": "openExternal" },
          { "id": "price-tag", "type": "Component", "name": "priceTag", "children": [
            { "id": "price-amount", "type": "Property", "name": "amount", "typeRef": { "type": "decimal" } }
          ] },
          { "id": "rating-stars", "type": "Component", "name": "ratingStars", "children": [
            { "id": "rating-value", "type": "Property", "name": "value", "typeRef": { "type": "int" } }
          ] },
          { "id": "stock-badge", "type": "Component", "name": "stockBadge", "children": [
            { "id": "stock-count", "type": "Property", "name": "count", "typeRef": { "type": "int" } }
          ] },
          { "id": "review-summary", "type": "Component", "name": "reviewSummary" }
        ]
      }],
      "associations": [
        { "id": "product-summary", "type": "Composition", "source": { "element": "product-page" }, "target": { "element": "review-summary" } },
        { "id": "product-stock", "type": "Composition", "source": { "element": "product-page" }, "target": { "element": "stock-badge" } },
        { "id": "product-highlight", "type": "Uses", "source": { "element": "product-page" }, "target": { "element": "highlight" } },
        { "id": "product-focus", "type": "Uses", "source": { "element": "product-page" }, "target": { "element": "auto-focus" } },
        { "id": "product-tooltip", "type": "Uses", "source": { "element": "product-page" }, "target": { "element": "tooltip-text" } },
        { "id": "product-price", "type": "Composition", "source": { "element": "product-page" }, "target": { "element": "price-tag" } },
        { "id": "product-rating", "type": "Composition", "source": { "element": "product-page" }, "target": { "element": "rating-stars" } },
        { "id": "product-share", "type": "Show Dialog", "source": { "element": "product-page" }, "target": { "element": "share-dialog" } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "store", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "web/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```javascript file web/app.js
class ProductController {
    static $inject = ["$mdDialog", "$routeParams"];

    constructor($mdDialog, $routeParams) {
        this.$mdDialog = $mdDialog;
        this.productId = $routeParams.id;
    }

    share() {
        this.$mdDialog.show({ controller: ShareDialog, templateUrl: "views/share.html" });
    }
}

class ShareDialog {
    close() {}
}

const app = angular.module("store", ["ngRoute", "ngMaterial"]);

app.config(["$routeProvider", function ($routeProvider) {
    $routeProvider.when("/products/:id", { templateUrl: "views/product.html", controller: "ProductController" });
}]);

app.controller("ProductController", ProductController);

app.directive("highlight", function () {
    return { restrict: "A", link: function (scope, element, attributes) { element.css("background", attributes.highlight); } };
});

app.directive("priceTag", function () {
    return { restrict: "E", scope: {}, bindToController: { amount: "<" }, controllerAs: "vm", controller: function () {}, template: "<b>{{ vm.amount }}</b>" };
});

app.component("ratingStars", {
    bindings: { value: "<", onRate: "&" },
    template: "<span ng-click='$ctrl.onRate({ value: 5 })'>{{ $ctrl.value }}</span>",
});

const helpWindow = { title: "Help", templateUrl: "views/help.html" };

function popoverFor(templateUrl) {
    return { templateUrl, placement: "top" };
}

const helpPopover = popoverFor("views/partials/help-popover.html");

class StockBadgeDirective {
    restrict = "E";
    scope = { count: "<" };
    templateUrl = "views/partials/stock-badge.html";
}

app.directive("stockBadge", () => new StockBadgeDirective());

const DirectiveHelper = {
    factory(type) {
        return (...dependencies) => new type(...dependencies);
    },
};

class ReviewSummaryDirective {
    restrict = "EA";
    templateUrl = "views/partials/review-summary.html";
}

app.directive("reviewSummary", DirectiveHelper.factory(ReviewSummaryDirective));

app.directive("autoFocus", ["$timeout", function ($timeout) {
    return function (scope, element) {
        $timeout(() => element[0].focus());
    };
}]);

function tooltipText($document) {
    return { restrict: "A", link: (scope, element, attributes) => element.attr("title", attributes.tooltipText) };
}

app.directive("tooltipText", ["$document", tooltipText]);

class OpenExternalDirective {
    link(scope, element) {
        element.on("click", () => window.open(element.attr("href")));
    }
}

app.directive("openExternal", DirectiveHelper.factory(OpenExternalDirective));
```

```html file web/views/partials/review-summary.html
<p>{{ vm.reviews.length }} reviews</p>
```

```html file web/views/partials/help-popover.html
<p ng-bind="vm.hint"></p>
```

```html file web/views/partials/filters.html
<label><input type="checkbox" ng-model="vm.inStock"> In stock</label>
```

```html file web/views/partials/stock-badge.html
<span class="badge" ng-bind="count"></span>
```

```html file web/views/product.html
<div highlight="yellow">
  <div ng-include="'views/partials/reviews.html'"></div>
  <price-tag amount="vm.price"></price-tag>
  <stock-badge count="vm.stock"></stock-badge>
  <button uib-popover-template="'views/partials/filters.html'">Filters</button>
  <div review-summary></div>
  <input auto-focus>
  <span tooltip-text="In stock">i</span>
</div>
```

```html file web/views/partials/reviews.html
<rating-stars value="vm.rating" on-rate="vm.rate(value)"></rating-stars>
```

```html file web/views/help.html
<p ng-bind="vm.text"></p>
```

```html file web/views/share.html
<md-dialog><md-button ng-click="vm.close()">Close</md-button></md-dialog>
```

```json expect
{
  "claims": [
    { "kind": "component.kind", "element": "product-page", "outcome": "verified", "actual": "Page" },
    { "kind": "component.kind", "element": "share-dialog", "outcome": "verified", "actual": "Dialog" },
    { "kind": "type.kind", "element": "highlight", "outcome": "verified", "actual": "object" },
    { "kind": "type.kind", "element": "auto-focus", "outcome": "verified", "actual": "object" },
    { "kind": "type.kind", "element": "tooltip-text", "outcome": "verified", "actual": "object" },
    { "kind": "type.kind", "element": "open-external", "outcome": "verified", "actual": "object" },
    { "kind": "intent.uses", "element": "product-focus", "outcome": "verified", "at": "web/views/product.html:7" },
    { "kind": "intent.uses", "element": "product-tooltip", "outcome": "verified", "at": "web/views/product.html:8" },
    { "kind": "component.kind", "element": "price-tag", "outcome": "verified", "expected": "Component" },
    { "kind": "component.kind", "element": "rating-stars", "outcome": "verified", "expected": "Component" },
    { "kind": "page.route", "element": "product-page", "outcome": "verified", "actual": "products/{id}" },
    { "kind": "property.route", "element": "product-id", "outcome": "verified", "actual": "true" },
    { "kind": "member.exists", "element": "price-amount", "outcome": "verified" },
    { "kind": "member.exists", "element": "rating-value", "outcome": "verified" },
    { "kind": "property.bindable", "element": "rating-value", "outcome": "verified", "expected": "false" },
    { "kind": "intent.uses", "element": "product-highlight", "outcome": "verified", "at": "web/views/product.html:1" },
    { "kind": "intent.uses", "element": "product-price", "outcome": "verified", "at": "web/views/product.html:3" },
    { "kind": "intent.uses", "element": "product-stock", "outcome": "verified", "at": "web/views/product.html:4" },
    { "kind": "component.kind", "element": "stock-badge", "outcome": "verified", "expected": "Component" },
    { "kind": "type.kind", "element": "review-summary", "outcome": "verified", "actual": "component" },
    { "kind": "intent.uses", "element": "product-summary", "outcome": "verified", "at": "web/views/product.html:6" },
    { "kind": "intent.target", "element": "product-summary", "outcome": "verified" },
    { "kind": "member.exists", "element": "stock-count", "outcome": "verified" },
    { "kind": "intent.uses", "element": "product-rating", "outcome": "verified", "at": "web/views/partials/reviews.html:1" },
    { "kind": "intent.opens", "element": "product-share", "outcome": "verified", "at": "web/app.js:10" }
  ],
  "findings": [
    { "rule": "claim/component.kind", "count": 0 },
    { "rule": "claim/intent.uses", "count": 0 },
    { "rule": "scope/unread", "count": 0 }
  ]
}
```

## angularjs-factory-returning-an-instance-of-a-class

An AngularJS factory or service whose function gives an instance of a class of the code's own registers that class under its name, as `.service("Name", Class)` does: AngularJS injects what the function returns. `ToastService`'s factory returns its static getter `ToastService.default`, `ClockService`'s, through an injection array, `new ClockService($interval)`, and `StoreService`'s function body returns its static field `StoreService.shared`. Each UI Service is its class, and no registration declares a second type of its name. `Settings`' factory returns an object literal, which still declares the element its name is. An adoption's `.factory("ToastService", () => ToastService.default)`, in a file not named for the class, was read as a second `ToastService`, so the modelled UI Service was found in neither, and both were reported as unmodelled.

```json case
{ "phase": "later", "kinds": ["type.exists"], "cases": ["optin/unmodelled.type"], "requirements": ["R2", "R38", "R49"], "packs": ["intent.core", "intent.ui"], "language": "typescript" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "client", "name": "Client", "type": "User Interface Package",
        "elements": [
          { "id": "toast-service", "type": "UI Service", "name": "ToastService" },
          { "id": "shown-toast", "type": "Contract", "name": "IShownToast" },
          { "id": "clock-service", "type": "UI Service", "name": "ClockService" },
          { "id": "store-service", "type": "UI Service", "name": "StoreService" },
          { "id": "settings", "type": "UI Service", "name": "Settings" }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "client", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } },
        "elements": [
          { "id": "must-be-modelled", "type": "Must Be Modelled", "name": "Must Be Modelled", "stereotypes": { "Must Be Modelled": { "What": ["Types"] } } }
        ] }]
    }
  }
}
```

```typescript file src/app/app.ts
namespace Client {
    angular.module("client", []);
}
```

```typescript file src/app/ToastHost/ToastHost.ts
namespace Client {
    export interface IShownToast {
        dismiss(): void;
    }

    export class ToastService {
        private static instance: ToastService;

        static get default(): ToastService {
            return ToastService.instance ??= new ToastService();
        }

        success(message: string): IShownToast {
            return { dismiss: () => {} };
        }
    }

    angular.module("client").factory("ToastService", () => ToastService.default);
}
```

```typescript file src/app/services/clock-service.ts
namespace Client {
    export class ClockService {
        constructor(private readonly $interval: ng.IIntervalService) {}

        now(): number {
            return Date.now();
        }
    }

    angular.module("client").factory("ClockService", ["$interval", ($interval: ng.IIntervalService) => new ClockService($interval)]);
}
```

```typescript file src/app/services/store-service.ts
namespace Client {
    export class StoreService {
        static readonly shared = new StoreService();

        get(key: string): string | null {
            return localStorage.getItem(key);
        }
    }

    angular.module("client").factory("StoreService", function () {
        return StoreService.shared;
    });
}
```

```typescript file src/app/services/settings.ts
namespace Client {
    angular.module("client").factory("Settings", () => ({ theme: "dark" }));
}
```

```json expect
{
  "claims": [
    { "kind": "type.exists", "element": "toast-service", "outcome": "verified", "at": "src/app/ToastHost/ToastHost.ts:6" },
    { "kind": "type.exists", "element": "clock-service", "outcome": "verified", "at": "src/app/services/clock-service.ts:2" },
    { "kind": "type.exists", "element": "store-service", "outcome": "verified", "at": "src/app/services/store-service.ts:2" },
    { "kind": "type.exists", "element": "settings", "outcome": "verified", "at": "src/app/services/settings.ts:2" }
  ],
  "findings": [
    { "rule": "claim/type.exists", "count": 0 },
    { "rule": "optin/unmodelled.type", "count": 0 }
  ]
}
```
