using Indotalent.Applications.Companies;
using Indotalent.Applications.InventoryTransactions;
using Indotalent.Applications.Scrappings;
using Indotalent.Models.Entities;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Indotalent.Pages.Scrappings
{
    public class ScrappingPdfModel : PageModel
    {
        private readonly ScrappingService _scrappingService;
        private readonly InventoryTransactionService _inventoryTransactionService;
        private readonly AspNetCompanyService _companyService;
        public ScrappingPdfModel(
            ScrappingService scrappingService,
            InventoryTransactionService inventoryTransactionService,
            AspNetCompanyService companyService)
        {
            _scrappingService = scrappingService;
            _inventoryTransactionService = inventoryTransactionService;
            _companyService = companyService;
        }

        public Scrapping? Scrapping { get; set; }
        public List<InventoryTransaction>? InventoryTransactions { get; set; }
        public AspNetCompany? AspNetCompany { get; set; }
        public Warehouse? Warehouse { get; set; }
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

            Scrapping = await _scrappingService
                .GetAll()
                .Include(x => x.Warehouse)
                .Where(x => x.Id == id)
                .FirstOrDefaultAsync();

            Warehouse = Scrapping?.Warehouse;

            InventoryTransactions = await _inventoryTransactionService
                .GetAll()
                .Where(x => x.ModuleId == id && x.ModuleName == nameof(Scrapping))
                .Include(x => x.Product)
                    .ThenInclude(x => x!.UnitMeasure)
                .ToListAsync();
        }
    }
}
