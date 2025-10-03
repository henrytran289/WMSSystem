using Indotalent.Applications.Companies;
using Indotalent.Applications.InventoryTransactions;
using Indotalent.Applications.TransferIns;
using Indotalent.Models.Entities;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Indotalent.Pages.TransferIns
{
    public class TransferInPdfModel : PageModel
    {
        private readonly TransferInService _transferInService;
        private readonly InventoryTransactionService _inventoryTransactionService;
        private readonly AspNetCompanyService _companyService;
        public TransferInPdfModel(
            TransferInService transferInService,
            InventoryTransactionService inventoryTransactionService,
            AspNetCompanyService companyService)
        {
            _transferInService = transferInService;
            _inventoryTransactionService = inventoryTransactionService;
            _companyService = companyService;
        }

        public TransferIn? TransferIn { get; set; }
        public List<InventoryTransaction>? InventoryTransactions { get; set; }
        public AspNetCompany? AspNetCompany { get; set; }
        public Warehouse? WarehouseFrom { get; set; }
        public Warehouse? WarehouseTo { get; set; }
        public string? CompanyAddress { get; set; }

        public async Task OnGetAsync(int? id)
        {
            AspNetCompany = await _companyService.GetDefaultCompanyAsync();

            CompanyAddress = string.Join(", ", new List<string>()
            {
                AspNetCompany?.Street ?? string.Empty,
                AspNetCompany?.City ?? string.Empty,
                AspNetCompany?.State ?? string.Empty,
                AspNetCompany?.Country ?? string.Empty,
                AspNetCompany?.ZipCode ?? string.Empty
            }.Where(s => !string.IsNullOrEmpty(s)));

            TransferIn = await _transferInService
                .GetAll()
                .Include(x => x.TransferOut)
                    .ThenInclude(x => x!.WarehouseFrom)
                .Include(x => x.TransferOut)
                    .ThenInclude(x => x!.WarehouseTo)
                .Where(x => x.Id == id)
                .FirstOrDefaultAsync();

            WarehouseFrom = TransferIn?.TransferOut?.WarehouseFrom;
            WarehouseTo = TransferIn?.TransferOut?.WarehouseTo;

            InventoryTransactions = await _inventoryTransactionService
                .GetAll()
                .Where(x => x.ModuleId == id && x.ModuleName == nameof(TransferIn))
                .Include(x => x.Product)
                    .ThenInclude(x => x!.UnitMeasure)
                .ToListAsync();
        }
    }
}
