# intent.opens

A component opens a dialog: a Show Dialog association in the User Interface designer, from the component (or one of its Component Operations) to a Component with the Dialog stereotype. It is a `presence` kind, an existence kind, `stated: always`, and the claim sits on the association. No eShopCustom or Java spike check states it: the kind comes from Common.Drift's User Interface facts. The `intent.ui` pack gives the vocabulary, and the Blazor reader finds a `Show` or `Open` call, or its `Async` form, whose type argument is the dialog.

## verified

The cart page asks before removing an item, opening the `RemoveItemDialog` through the dialog service, and the model has a Show Dialog from the page to that dialog.

```json case
{ "phase": 6, "kinds": ["intent.opens"], "requirements": ["R2", "R8"], "packs": ["intent.core", "intent.ui"], "language": "csharp" }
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
              { "id": "remove-item-dialog", "type": "Component", "name": "RemoveItemDialog",
                "stereotypes": { "Dialog": {} } }
            ] }
        ]
      }],
      "associations": [
        { "id": "cart-opens-remove-item", "type": "Show Dialog",
          "source": { "element": "cart-page" }, "target": { "element": "remove-item-dialog" } }
      ]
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
@inject IDialogService DialogService

<PageTitle>Shopping Bag | AdventureWorks</PageTitle>

@code {
    private async Task RemoveAsync(BasketItem item)
    {
        var dialog = await DialogService.ShowAsync<RemoveItemDialog>("Remove item");
        if (!(await dialog.Result).Canceled)
        {
            await Basket.SetQuantityAsync(item.ProductId, 0);
        }
    }
}
```

```json expect
{
  "claims": [
    { "kind": "intent.opens", "element": "cart-opens-remove-item", "outcome": "verified",
      "expected": "present", "actual": "present", "at": "src/WebApp/Components/Pages/Cart/CartPage.razor:10" }
  ]
}
```

## react-dialog-rendered

The standard User Interface designer (2.0.0) has a Dialog element type. A React component opens a dialog by rendering it, here only while its state says so: the stock React reader reads the dialog's tag in the component's JSX. The cart page renders no `ClearCartDialog`, so that Show Dialog is contradicted.

```json case
{ "phase": 6, "kinds": ["intent.opens"], "requirements": ["R2", "R8", "R38"], "packs": ["intent.core", "intent.ui"], "language": "typescript" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "storefront", "name": "Storefront", "type": "User Interface Package",
        "elements": [
          { "id": "cart-page", "type": "Page", "name": "CartPage", "stereotypes": { "Page": { "Route": "/cart" } } },
          { "id": "remove-item-dialog", "type": "Dialog", "name": "RemoveItemDialog" },
          { "id": "clear-cart-dialog", "type": "Dialog", "name": "ClearCartDialog" }
        ]
      }],
      "associations": [
        { "id": "cart-opens-remove-item", "type": "Show Dialog", "source": { "element": "cart-page" }, "target": { "element": "remove-item-dialog" } },
        { "id": "cart-opens-clear-cart", "type": "Show Dialog", "source": { "element": "cart-page" }, "target": { "element": "clear-cart-dialog" } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "shop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```tsx file src/CartPage.tsx
import { useState } from 'react';
import { RemoveItemDialog } from './RemoveItemDialog';
import { ClearCartDialog } from './ClearCartDialog';

export default function CartPage() {
    const [removing, setRemoving] = useState<string | null>(null);
    return (
        <section>
            <button onClick={() => setRemoving('sku-1')}>Remove</button>
            {removing && <RemoveItemDialog sku={removing} onClose={() => setRemoving(null)} />}
        </section>
    );
}
```

```tsx file src/RemoveItemDialog.tsx
export function RemoveItemDialog({ sku, onClose }: { sku: string; onClose(): void }) {
    return <dialog open><button onClick={onClose}>Remove {sku}</button></dialog>;
}
```

```tsx file src/ClearCartDialog.tsx
export function ClearCartDialog() {
    return <dialog open>Clear?</dialog>;
}
```

```json expect
{
  "claims": [
    { "kind": "intent.opens", "element": "cart-opens-remove-item", "outcome": "verified", "at": "src/CartPage.tsx:10" },
    { "kind": "intent.opens", "element": "cart-opens-clear-cart", "outcome": "contradicted", "expected": "present" }
  ],
  "findings": [
    { "rule": "claim/intent.opens", "severity": "error", "subject": "cart-opens-clear-cart" }
  ]
}
```

## angular-dialog-rendered-behind-a-flag

An Angular component that shows a dialog by rendering it behind a flag, with no dialog service: the user list renders `<app-modal [isOpen]="showDeleteModal()">`, which the stock Angular reader reads by the modal's `selector`, as it reads a React or Vue dialog's tag. The dashboard renders no modal, so its Show Dialog is contradicted. Nothing in the modal's own code says it is a dialog (only a dialog service's `open` does), so its kind can't be verified, as a React or Vue dialog's can't.

```json case
{ "phase": "later", "kinds": ["intent.opens", "component.kind"], "requirements": ["R2", "R8", "R38"], "packs": ["intent.core", "intent.ui"], "language": "typescript" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "app", "name": "App", "type": "User Interface Package",
        "elements": [
          { "id": "user-list", "type": "Component", "name": "UserList" },
          { "id": "dashboard", "type": "Component", "name": "Dashboard" },
          { "id": "modal", "type": "Dialog", "name": "Modal" }
        ]
      }],
      "associations": [
        { "id": "user-list-opens-modal", "type": "Show Dialog", "source": { "element": "user-list" }, "target": { "element": "modal" } },
        { "id": "dashboard-opens-modal", "type": "Show Dialog", "source": { "element": "dashboard" }, "target": { "element": "modal" } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "app", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```typescript file src/modal.ts
import { Component, input, output } from '@angular/core';

@Component({
    selector: 'app-modal',
    template: `
        @if (isOpen()) {
            <div class="backdrop">
                <div role="dialog" aria-modal="true"><ng-content /></div>
            </div>
        }
    `,
})
export class Modal {
    readonly isOpen = input.required<boolean>();
    readonly closed = output<void>();
}
```

```typescript file src/user-list.ts
import { Component, signal } from '@angular/core';
import { Modal } from './modal';

@Component({
    selector: 'app-user-list',
    imports: [Modal],
    template: `
        <button (click)="showDeleteModal.set(true)">Delete</button>
        <app-modal [isOpen]="showDeleteModal()" (closed)="showDeleteModal.set(false)">
            <p>Delete this user?</p>
        </app-modal>
    `,
})
export class UserList {
    readonly showDeleteModal = signal(false);
}
```

```typescript file src/dashboard.ts
import { Component } from '@angular/core';

@Component({ selector: 'app-dashboard', template: `<h1>Dashboard</h1>` })
export class Dashboard {}
```

```json expect
{
  "claims": [
    { "kind": "intent.opens", "element": "user-list-opens-modal", "outcome": "verified", "at": "src/user-list.ts:9" },
    { "kind": "intent.opens", "element": "dashboard-opens-modal", "outcome": "contradicted" },
    { "kind": "component.kind", "element": "modal", "outcome": "cantVerify", "reason": "noRule" }
  ],
  "findings": [
    { "rule": "claim/intent.opens", "severity": "error", "subject": "dashboard-opens-modal" }
  ]
}
```

## contradicted-not-opened

The cart page now removes items without asking, and the model's Show Dialog still says it opens the dialog. The page is found and nothing in it opens the dialog, so its silence says `absent`.

```json case
{ "phase": 6, "base": "verified", "kinds": ["intent.opens"], "cases": ["engine/silence"], "requirements": ["R3", "R8"], "packs": ["intent.core", "intent.ui"], "language": "csharp" }
```

```razor file src/WebApp/Components/Pages/Cart/CartPage.razor
@page "/cart"
@inject BasketState Basket

<PageTitle>Shopping Bag | AdventureWorks</PageTitle>

@code {
    private async Task RemoveAsync(BasketItem item)
    {
        await Basket.SetQuantityAsync(item.ProductId, 0);
    }
}
```

```json expect
{
  "claims": [
    { "kind": "intent.opens", "element": "cart-opens-remove-item", "outcome": "contradicted",
      "expected": "present", "actual": "none", "fromSilence": true }
  ],
  "findings": [
    { "rule": "claim/intent.opens", "severity": "error", "subject": "cart-opens-remove-item", "messageContains": "RemoveItemDialog" }
  ]
}
```

## typescript-reached-through-its-own-static-member

Code written in namespaces reaches a dialog the injector holds as a singleton through the dialog's own static member (`AdvancedMappingDialog.instance.open(...)`), and a helper through its static method (`Common.Model.Clipboard.copy(...)`): naming the type is using it, as a call made on an instance of it is. `AssociationNode` names neither, so its Show Dialog isn't borne out. An adoption's tree nodes opened their dialogs this way.

```json case
{ "phase": 6, "kinds": ["intent.opens", "intent.uses"], "requirements": ["R2", "R8", "R38"], "packs": ["intent.core", "intent.ui"], "language": "typescript" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "app", "name": "App", "type": "User Interface Package",
        "elements": [
          { "id": "element-node", "type": "View Model", "name": "ElementTreeNode" },
          { "id": "association-node", "type": "View Model", "name": "AssociationNode" },
          { "id": "mapping-dialog", "type": "Dialog", "name": "AdvancedMappingDialog" },
          { "id": "clipboard", "type": "UI Service", "name": "Clipboard" }
        ]
      }],
      "associations": [
        { "id": "element-opens-mapping", "type": "Show Dialog", "source": { "element": "element-node" }, "target": { "element": "mapping-dialog" } },
        { "id": "element-uses-clipboard", "type": "Uses", "source": { "element": "element-node" }, "target": { "element": "clipboard" } },
        { "id": "association-opens-mapping", "type": "Show Dialog", "source": { "element": "association-node" }, "target": { "element": "mapping-dialog" } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "app", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```typescript file src/mapping/advanced-mapping-dialog.ts
namespace Common.Model {
    export class AdvancedMappingDialog {
        private static _instance: AdvancedMappingDialog;

        static get instance(): AdvancedMappingDialog {
            return this._instance || (this._instance = new AdvancedMappingDialog());
        }

        open(name: string): void {}
    }

    export class Clipboard {
        static copy(text: string): void {}
    }
}
```

```typescript file src/tree/element-tree-node.ts
namespace Common.Model {
    export class ElementTreeNode {
        openMapping(): void {
            AdvancedMappingDialog.instance.open("mapping");
        }

        copyName(): void {
            Common.Model.Clipboard.copy("name");
        }
    }
}
```

```typescript file src/tree/association-node.ts
namespace Common.Model {
    export class AssociationNode {
        label(): string {
            return "association";
        }
    }
}
```

```json expect
{
  "claims": [
    { "kind": "intent.opens", "element": "element-opens-mapping", "outcome": "verified", "at": "src/tree/element-tree-node.ts:4" },
    { "kind": "intent.uses", "element": "element-uses-clipboard", "outcome": "verified", "at": "src/tree/element-tree-node.ts:8" },
    { "kind": "intent.opens", "element": "association-opens-mapping", "outcome": "contradicted" }
  ]
}
```

## typescript-reached-through-an-interface-it-implements

A tree node opens the stereotype picker through its manager's field, typed by an interface the dialog implements (`this.manager.stereotypeDialog.open(...)`, an `IStereotypeDialog`), as a tree view's host hands its nodes the dialog it was injected with. The dialog is the interface's one implementation in the code, so the node's call is made on it. `AskNode` calls `IConfirm`, which a dialog and a console prompt both implement, so which one it reaches isn't known and its Show Dialog isn't borne out.

```json case
{ "phase": 6, "kinds": ["intent.opens"], "requirements": ["R2", "R8", "R38"], "packs": ["intent.core", "intent.ui"], "language": "typescript" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "app", "name": "App", "type": "User Interface Package",
        "elements": [
          { "id": "stereotype-node", "type": "View Model", "name": "StereotypeNode" },
          { "id": "ask-node", "type": "View Model", "name": "AskNode" },
          { "id": "stereotype-dialog", "type": "Dialog", "name": "SelectStereotypeDialog" },
          { "id": "confirm-dialog", "type": "Dialog", "name": "ConfirmDialog" }
        ]
      }],
      "associations": [
        { "id": "stereotype-node-opens-picker", "type": "Show Dialog", "source": { "element": "stereotype-node" }, "target": { "element": "stereotype-dialog" } },
        { "id": "ask-node-opens-confirm", "type": "Show Dialog", "source": { "element": "ask-node" }, "target": { "element": "confirm-dialog" } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "app", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```typescript file src/dialogs/select-stereotype-dialog.ts
namespace Common {
    export interface IStereotypeDialog {
        open(names: string[]): Promise<string>;
    }

    export class SelectStereotypeDialog implements IStereotypeDialog {
        open(names: string[]): Promise<string> {
            return Promise.resolve(names[0]);
        }
    }
}
```

```typescript file src/dialogs/confirm.ts
namespace Common {
    export interface IConfirm {
        ask(question: string): Promise<boolean>;
    }

    export class ConfirmDialog implements IConfirm {
        ask(question: string): Promise<boolean> {
            return Promise.resolve(true);
        }
    }

    export class ConsoleConfirm implements IConfirm {
        ask(question: string): Promise<boolean> {
            return Promise.resolve(false);
        }
    }
}
```

```typescript file src/tree/tree-manager.ts
namespace Common {
    export class TreeManager {
        constructor(public readonly stereotypeDialog: IStereotypeDialog, public readonly confirm: IConfirm) {}
    }
}
```

```typescript file src/tree/stereotype-node.ts
namespace Common {
    export class StereotypeNode {
        constructor(private readonly manager: TreeManager) {}

        addStereotype(): void {
            this.manager.stereotypeDialog.open(["Audit"]);
        }
    }
}
```

```typescript file src/tree/ask-node.ts
namespace Common {
    export class AskNode {
        constructor(private readonly manager: TreeManager) {}

        remove(): void {
            this.manager.confirm.ask("Remove?");
        }
    }
}
```

```json expect
{
  "claims": [
    { "kind": "intent.opens", "element": "stereotype-node-opens-picker", "outcome": "verified", "at": "src/tree/stereotype-node.ts:6" },
    { "kind": "intent.opens", "element": "ask-node-opens-confirm", "outcome": "contradicted" }
  ]
}
```

## typescript-opened-by-a-view-model-the-component-owns

The model tree's Show Dialog is drawn from the component, which says what the component does, whichever part of it does it: the tree node View Model it uses opens the mapping dialog, so the component opens it. Nothing in its scope opens the confirmation dialog, and a Show Dialog from its `refresh` operation is that operation's own code only, which opens nothing.

```json case
{ "phase": 6, "kinds": ["intent.opens"], "requirements": ["R2", "R8", "R38"], "packs": ["intent.core", "intent.ui"], "language": "typescript" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "app", "name": "App", "type": "User Interface Package",
        "elements": [
          { "id": "model-tree", "type": "Component", "name": "ModelTree",
            "children": [ { "id": "model-tree-refresh", "type": "Component Operation", "name": "refresh" } ] },
          { "id": "element-node", "type": "View Model", "name": "ElementTreeNode" },
          { "id": "mapping-dialog", "type": "Dialog", "name": "AdvancedMappingDialog" },
          { "id": "confirm-dialog", "type": "Dialog", "name": "ConfirmDialog" }
        ]
      }],
      "associations": [
        { "id": "model-tree-uses-node", "type": "Uses", "source": { "element": "model-tree" }, "target": { "element": "element-node" } },
        { "id": "model-tree-opens-mapping", "type": "Show Dialog", "source": { "element": "model-tree" }, "target": { "element": "mapping-dialog" } },
        { "id": "model-tree-opens-confirm", "type": "Show Dialog", "source": { "element": "model-tree" }, "target": { "element": "confirm-dialog" } },
        { "id": "refresh-opens-mapping", "type": "Show Dialog", "source": { "element": "model-tree-refresh" }, "target": { "element": "mapping-dialog" } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "app", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```typescript file src/mapping/advanced-mapping-dialog.ts
namespace Common.Model {
    export class AdvancedMappingDialog {
        private static _instance: AdvancedMappingDialog;

        static get instance(): AdvancedMappingDialog {
            return this._instance || (this._instance = new AdvancedMappingDialog());
        }

        open(name: string): void {}
    }

    export class ConfirmDialog {
        open(question: string): void {}
    }
}
```

```typescript file src/tree/element-tree-node.ts
namespace Common.Model {
    export class ElementTreeNode {
        openMapping(): void {
            AdvancedMappingDialog.instance.open("mapping");
        }
    }
}
```

```typescript file src/tree/model-tree.ts
namespace Common.Model {
    export class ModelTree {
        private readonly root = new ElementTreeNode();

        refresh(): void {
            console.log("refresh");
        }
    }
}
```

```json expect
{
  "claims": [
    { "kind": "intent.opens", "element": "model-tree-opens-mapping", "outcome": "verified", "at": "src/tree/element-tree-node.ts:4" },
    { "kind": "intent.opens", "element": "model-tree-opens-confirm", "outcome": "contradicted" },
    { "kind": "intent.opens", "element": "refresh-opens-mapping", "outcome": "contradicted" }
  ]
}
```

## typescript-opened-by-what-an-owned-view-model-inherits

The model tree's package node opens the stereotype dialog through the context-menu action it inherits from its base class, so the component that uses the node opens it. A class beside the base that the node doesn't derive from opens the confirmation dialog, which stays outside the component's scope.

```json case
{ "phase": 6, "kinds": ["intent.opens"], "requirements": ["R2", "R8", "R38"], "packs": ["intent.core", "intent.ui"], "language": "typescript" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "app", "name": "App", "type": "User Interface Package",
        "elements": [
          { "id": "model-tree", "type": "Component", "name": "ModelTree" },
          { "id": "package-node", "type": "View Model", "name": "PackageTreeNode" },
          { "id": "stereotype-dialog", "type": "Dialog", "name": "SelectStereotypeDialog" },
          { "id": "confirm-dialog", "type": "Dialog", "name": "ConfirmDialog" }
        ]
      }],
      "associations": [
        { "id": "model-tree-uses-node", "type": "Uses", "source": { "element": "model-tree" }, "target": { "element": "package-node" } },
        { "id": "model-tree-opens-stereotype", "type": "Show Dialog", "source": { "element": "model-tree" }, "target": { "element": "stereotype-dialog" } },
        { "id": "model-tree-opens-confirm", "type": "Show Dialog", "source": { "element": "model-tree" }, "target": { "element": "confirm-dialog" } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "app", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```typescript file src/dialogs/select-stereotype-dialog.ts
namespace Common.Model {
    export class SelectStereotypeDialog {
        open(names: string[]): void {}
    }

    export class ConfirmDialog {
        open(question: string): void {}
    }
}
```

```typescript file src/tree/stereotypeable-node-base.ts
namespace Common.Model {
    export abstract class StereotypeableNodeBase {
        protected readonly stereotypeDialog = new SelectStereotypeDialog();

        addStereotype(): void {
            this.stereotypeDialog.open(["Table"]);
        }
    }

    export class DeletableNode {
        protected readonly confirmDialog = new ConfirmDialog();

        remove(): void {
            this.confirmDialog.open("Delete?");
        }
    }
}
```

```typescript file src/tree/package-tree-node.ts
namespace Common.Model {
    export class PackageTreeNode extends StereotypeableNodeBase {
        rename(name: string): void {
            console.log(name);
        }
    }
}
```

```typescript file src/tree/model-tree.ts
namespace Common.Model {
    export class ModelTree {
        private readonly root = new PackageTreeNode();
    }
}
```

```json expect
{
  "claims": [
    { "kind": "intent.opens", "element": "model-tree-opens-stereotype", "outcome": "verified", "at": "src/tree/stereotypeable-node-base.ts:6" },
    { "kind": "intent.opens", "element": "model-tree-opens-confirm", "outcome": "contradicted" }
  ]
}
```

## blazor-opened-and-navigated-by-a-view-model-the-page-owns

The cart page hands its actions to a View Model it is injected with: the View Model opens the remove dialog and navigates to checkout. Both links are drawn from the page, which says what the page does, so both are borne out in the View Model's code.

```json case
{ "phase": 6, "kinds": ["intent.opens", "intent.navigates"], "requirements": ["R2", "R8"], "packs": ["intent.core", "intent.ui"], "language": "csharp" }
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
              { "id": "checkout-page", "type": "Component", "name": "CheckoutPage",
                "stereotypes": { "Page": { "Route": "/checkout" } } },
              { "id": "cart-view-model", "type": "View Model", "name": "CartViewModel" },
              { "id": "remove-item-dialog", "type": "Component", "name": "RemoveItemDialog",
                "stereotypes": { "Dialog": {} } }
            ] }
        ]
      }],
      "associations": [
        { "id": "cart-uses-view-model", "type": "Uses",
          "source": { "element": "cart-page" }, "target": { "element": "cart-view-model" } },
        { "id": "cart-opens-remove-item", "type": "Show Dialog",
          "source": { "element": "cart-page" }, "target": { "element": "remove-item-dialog" } },
        { "id": "cart-navigates-checkout", "type": "Navigation",
          "source": { "element": "cart-page" }, "target": { "element": "checkout-page" } }
      ]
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
@inject CartViewModel Model

<PageTitle>Shopping Bag | AdventureWorks</PageTitle>

<p>@Model.Count items</p>
```

```csharp file src/WebApp/Components/Pages/Cart/CartViewModel.cs
using Microsoft.AspNetCore.Components;

namespace WebApp.Components.Pages.Cart;

public class CartViewModel(IDialogService dialogs, NavigationManager navigation)
{
    public int Count { get; private set; }

    public async Task RemoveAsync()
    {
        var dialog = await dialogs.ShowAsync<RemoveItemDialog>("Remove item");
        if (!(await dialog.Result).Canceled)
        {
            Count--;
        }
    }

    public void Checkout() => navigation.NavigateTo("/checkout");
}
```

```json expect
{
  "claims": [
    { "kind": "intent.opens", "element": "cart-opens-remove-item", "outcome": "verified", "at": "src/WebApp/Components/Pages/Cart/CartViewModel.cs:11" },
    { "kind": "intent.navigates", "element": "cart-navigates-checkout", "outcome": "verified", "at": "src/WebApp/Components/Pages/Cart/CartViewModel.cs:18" }
  ]
}
```
