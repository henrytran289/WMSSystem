using Indotalent.Applications.AdjustmentPluss;
using Indotalent.Applications.Companies;
using Indotalent.Applications.InventoryTransactions;
using Indotalent.Models.Entities;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Indotalent.Pages.PositiveAdjustments
{
    public class PositiveAdjustmentPdfModel : PageModel
    {
        private readonly AdjustmentPlusService _adjustmentPlusService;
        private readonly InventoryTransactionService _inventoryTransactionService;
        private readonly AspNetCompanyService _companyService;
        public PositiveAdjustmentPdfModel(
            AdjustmentPlusService adjustmentPlusService,
            InventoryTransactionService inventoryTransactionService,
            AspNetCompanyService companyService)
        {
            _adjustmentPlusService = adjustmentPlusService;
            _inventoryTransactionService = inventoryTransactionService;
            _companyService = companyService;
        }

        public AdjustmentPlus? AdjustmentPlus { get; set; }
        public List<InventoryTransaction>? InventoryTransactions { get; set; }
        public AspNetCompany? AspNetCompany { get; set; }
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

            AdjustmentPlus = await _adjustmentPlusService
                .GetAll()
                .Where(x => x.Id == id)
                .FirstOrDefaultAsync();

            InventoryTransactions = await _inventoryTransactionService
                .GetAll()
                .Where(x => x.ModuleId == id && x.ModuleName == nameof(AdjustmentPlus))
                .Include(x => x.Warehouse)
                .Include(x => x.Product)
                    .ThenInclude(x => x!.UnitMeasure)
                .ToListAsync();

        }
    }
}
