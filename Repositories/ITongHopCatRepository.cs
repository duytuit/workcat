using Dapper;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using workcat.Models;  
using workcat.Repositories;
using Microsoft.Extensions.Configuration;
using System.Data; 
namespace workcat.Repositories
{
    public interface ITongHopCatRepository
    {
        Task<List<TongHopCat>> GetTongHopAsync(
            DateTime fromDate,
            DateTime toDate,
            List<string> solot,
            List<string> soday,
            List<string> maCD,
            List<string> chungloaiday);
        DataTable TestSmart();
    }

}