using Intent.RoslynWeaver.Attributes;
using Microsoft.AspNetCore.Components;
using MudBlazor.ExampleApp.Client.HttpClients;
using MudBlazor.ExampleApp.Client.HttpClients.Common;
using MudBlazor.ExampleApp.Client.HttpClients.Contracts.Services.Invoices;

[assembly: DefaultIntentManaged(Mode.Merge)]
[assembly: IntentTemplate("Intent.Blazor.Templates.Client.PageCodeBehindTemplate", Version = "1.0")]

namespace MudBlazor.ExampleApp.Client.Components.Pages.Invoices
{
    public partial class InvoiceList
    {
        public PagedResult<InvoiceDto>? Model { get; set; }
        [Inject]
        public NavigationManager NavigationManager { get; set; } = default!;
        [Inject]
        public IInvoiceService InvoiceService { get; set; } = default!;
        [Inject]
        public ISnackbar Snackbar { get; set; } = default!;

        private void AddInvoiceClick()
        {
            NavigationManager.NavigateTo("invoices/add");
        }

        private void OnRowClicked(string invoiceId)
        {
            NavigationManager.NavigateTo($"invoices/{Guid.Parse(invoiceId)}");
        }

        private async Task FetchDataGridData(int pageNo, int pageSize, string sorting)
        {
            try
            {
                Model = await InvoiceService.GetInvoicesAsync(
                    pageNo,
                    pageSize,
                    sorting);
            }
            catch (Exception e)
            {
                Snackbar.Add(e.Message, Severity.Error);
            }
        }
    }
}