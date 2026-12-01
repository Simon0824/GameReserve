using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;

namespace SharedKernel.Domain.Abstractions;
public class PagedList<T>
{
    public List<T> Query {get;}
    public int CurrrentPage {get;}
    public int PageSize {get;}
    public int TotalCount {get;}
    public bool HasPreviousPage => CurrrentPage > 1;
    public bool HasNextsPage => CurrrentPage * PageSize < TotalCount;

    private PagedList(List<T> query, int currrentPage, int pageSize, int totalCount)
    {
        Query = query;
        CurrrentPage = currrentPage;
        PageSize = pageSize;
        TotalCount = totalCount;
    }

    public static async Task<PagedList<T>> CreatePageList(IQueryable<T> query, int? page, int? pageSize)
    {
        int currentPage = page ?? 1;
        int currentPageSize = pageSize ?? 10;

        if(currentPage < 1) 
                    currentPage = 1;
            
        if(currentPageSize < 1) 
                    currentPageSize = 10;

        if(query.Provider is IAsyncQueryProvider)
        {
            var totalCount = await query.CountAsync();


            var items = await query.Skip((currentPage - 1) * currentPageSize).Take(currentPageSize).ToListAsync();

            return new(items, currentPage, currentPageSize, totalCount); 
        }
        else
        {
            var totalCount = query.Count();


            var items = query.Skip((currentPage - 1) * currentPageSize).Take(currentPageSize).ToList();

            return new(items, currentPage, currentPageSize, totalCount); 
        }
    }
}