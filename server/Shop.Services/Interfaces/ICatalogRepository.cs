using Shop.Services.DTOs;
using System;
using System.Collections.Generic;
using System.Text;

namespace Shop.Services.Interfaces
{
    public interface ICatalogRepository
    {
        Task<CatalogLookups> GetLookupsAsync(CancellationToken ct);
        // SearchAsync, GetDetailsAsync, GetByIdsAsync, GetAllAsync: from card 1.5 on
    }
}
