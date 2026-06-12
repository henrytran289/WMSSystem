using Indotalent.Data;
using Indotalent.Models.DTOs;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Indotalent.Services
{
    public class SalesReportService
    {
        private readonly ApplicationDbContext _context;

        // Channel map — mở rộng sau khi có nhiều store
        private static readonly Dictionary<string, long> StoreChannelMap = new()
        {
            { "1001", 5637145326L },
            // { "1002", 5637145327L },  thêm store mới vào đây
        };

        private const long AllStoresChannelId = 5637145326L; // tạm thời, sửa sau

        public SalesReportService(ApplicationDbContext context)
        {
            _context = context;
        }

        private long ResolveChannelId(string? storeCode)
        {
            if (string.IsNullOrEmpty(storeCode) || storeCode == "ALL")
                return AllStoresChannelId; // TODO: loop nhiều channel khi có nhiều store
            return StoreChannelMap.TryGetValue(storeCode, out var id) ? id : AllStoresChannelId;
        }

        public async Task<List<SalesByDateReportDTO>> GetSalesByDateAsync(
            string? storeCode,
            DateTime startDate,
            DateTime endDate,
            string? userId = null)
        {
            var channelId = ResolveChannelId(storeCode);

            var sql = "EXEC [crt].[GETSALESBYDATEREPORT] " +
                      "@bi_ChannelId, @dt_StartDate, @dt_EndDate, @nvc_UserId";

            return await _context.Database
                .SqlQueryRaw<SalesByDateReportDTO>(sql,
                    new SqlParameter("@bi_ChannelId", channelId),
                    new SqlParameter("@dt_StartDate", startDate.Date),
                    new SqlParameter("@dt_EndDate",   endDate.Date),
                    new SqlParameter("@nvc_UserId", (object?)userId ?? DBNull.Value))
                .ToListAsync();
        }

        public async Task<List<SalesByStaffReportDTO>> GetSalesByStaffAsync(
    string? storeCode,
    DateTime startDate,
    DateTime endDate,
    string? staffKeyword)
        {
            var channelId = ResolveChannelId(storeCode);

            var sql =
                "EXEC [crt].[GETSALESBYSTAFFREPORT] " +
                "@bi_ChannelId, @dt_StartDate, @dt_EndDate, @nvc_Staff";

            return await _context.Database
                .SqlQueryRaw<SalesByStaffReportDTO>(
                    sql,
                    new SqlParameter("@bi_ChannelId", channelId),
                    new SqlParameter("@dt_StartDate", startDate.Date),
                    new SqlParameter("@dt_EndDate", endDate.Date),
                    new SqlParameter("@nvc_Staff",
                        (object?)staffKeyword ?? DBNull.Value))
                .ToListAsync();
        }
    }
}