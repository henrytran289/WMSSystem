using Indotalent.Applications.AdjustmentMinuss;
using Indotalent.Applications.Companies;
using Indotalent.Applications.InventoryTransactions;
using Indotalent.Models.Entities;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Indotalent.Pages.NegativeAdjustments
{
    public class NegativeAdjustmentPdfModel : PageModel
    {
        private readonly AdjustmentMinusService _adjustmentMinusService;
        private readonly InventoryTransactionService _inventoryTransactionService;
        private readonly AspNetCompanyService _companyService;
        public NegativeAdjustmentPdfModel(
            AdjustmentMinusService adjustmentMinusService,
            InventoryTransactionService inventoryTransactionService,
            AspNetCompanyService companyService)
        {
            _adjustmentMinusService = adjustmentMinusService;
            _inventoryTransactionService = inventoryTransactionService;
            _companyService = companyService;
        }

        public AdjustmentMinus? AdjustmentMinus { get; set; }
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

            AdjustmentMinus = await _adjustmentMinusService
                .GetAll()
                .Where(x => x.Id == id)
                .FirstOrDefaultAsync();

            InventoryTransactions = await _inventoryTransactionService
                .GetAll()
                .Where(x => x.ModuleId == id && x.ModuleName == nameof(AdjustmentMinus))
                .Include(x => x.Warehouse)
                .Include(x => x.Product)
                    .ThenInclude(x => x!.UnitMeasure)
                .ToListAsync();

        }
    }
}
