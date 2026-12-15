using System.Linq.Expressions;
using SmartProcure.Shared.Models;
using Microsoft.EntityFrameworkCore.Query;

namespace SmartProcure.Infrastructure.Interfaces.Common
{
    public interface IBaseRepository<TEntity> where TEntity : class
    {
        Task<TEntity> GetByIdAsync<T>(T id, Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>>? includes = null, bool ignoreQueryFilter = false);

        #region SingleOrDefault
        Task<TEntity> GetSingleOrDefaultAsync(bool ignoreQueryFilter = false);

        Task<TEntity> GetSingleOrDefaultAsync(Expression<Func<TEntity, bool>> predicate,
            Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>>? orderBy = null,
            Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>>? includes = null,
            bool ignoreQueryFilter = false);

        Task<TEntity> GetSingleOrDefaultAsync(
            string orderBy,
            bool isSortAscending = false,
            Expression<Func<TEntity, bool>>? predicate = null,
            Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>>? includes = null, bool ignoreQueryFilter = false);

        Task<TResult> GetSingleOrDefaultAsyncWithProjection<TResult>(Expression<Func<TEntity, TResult>> selector,
            bool ignoreQueryFilter = false);

        Task<TResult> GetSingleOrDefaultAsyncWithProjection<TResult>(
            Expression<Func<TEntity, TResult>> selector,
            Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>>? orderBy = null,
            Expression<Func<TEntity, bool>>? predicate = null,
            Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>>? includes = null, bool ignoreQueryFilter = false);

        Task<TResult> GetSingleOrDefaultAsyncWithProjection<TResult>(
            Expression<Func<TEntity, TResult>> selector,
            string? orderBy = null,
            bool isSortAscending = false,
            Expression<Func<TEntity, bool>>? predicate = null,
            Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>>? includes = null, bool ignoreQueryFilter = false);
        #endregion

        #region Single
        Task<TEntity> GetSingleAsync(bool ignoreQueryFilter = false);

        Task<TEntity> GetSingleAsync(Expression<Func<TEntity, bool>> predicate,
            Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>>? orderBy = null,
            Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>>? includes = null,
            bool ignoreQueryFilter = false);

        Task<TEntity> GetSingleAsync(
            string orderBy,
            bool isSortAscending = false,
            Expression<Func<TEntity, bool>>? predicate = null,
            Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>>? includes = null, bool ignoreQueryFilter = false);

        Task<TResult> GetSingleAsyncWithProjection<TResult>(Expression<Func<TEntity, TResult>> selector,
            bool ignoreQueryFilter = false);

        Task<TResult> GetSingleAsyncWithProjection<TResult>(
            Expression<Func<TEntity, TResult>> selector,
            Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>>? orderBy = null,
            Expression<Func<TEntity, bool>>? predicate = null,
            Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>>? includes = null, bool ignoreQueryFilter = false);

        Task<TResult> GetSingleAsyncWithProjection<TResult>(
            Expression<Func<TEntity, TResult>> selector,
            string? orderBy = null,
            bool isSortAscending = false,
            Expression<Func<TEntity, bool>>? predicate = null,
            Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>>? includes = null, bool ignoreQueryFilter = false);
        #endregion

        #region FirstOrDefault
        Task<TEntity> GetFirstOrDefaultAsync(bool ignoreQueryFilter = false);

        Task<TEntity> GetFirstOrDefaultAsync(
            string orderBy,
            bool isSortAscending = false,
            Expression<Func<TEntity, bool>>? predicate = null,
            Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>>? includes = null, bool ignoreQueryFilter = false);

        Task<TEntity> GetFirstOrDefaultAsync(Expression<Func<TEntity, bool>> predicate,
            Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>>? orderBy = null,
            Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>>? includes = null, bool ignoreQueryFilter = false);

        Task<TEntity> GetFirstOrDefaultAsyncNoTracking(Expression<Func<TEntity, bool>> predicate,
            Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> orderBy = null,
            Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>> includes = null, bool ignoreQueryFilter = false);

        Task<TResult> GetFirstOrDefaultAsyncWithProjection<TResult>(Expression<Func<TEntity, TResult>> selector,
            bool ignoreQueryFilter = false);

        Task<TResult> GetFirstOrDefaultAsyncWithProjection<TResult>(
            Expression<Func<TEntity, TResult>> selector,
            Expression<Func<TEntity, bool>> predicate,
            Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>>? orderBy = null,
            Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>>? includes = null,
            bool ignoreQueryFilter = false);

        Task<TResult> GetFirstOrDefaultAsyncWithProjection<TResult>(
            Expression<Func<TEntity, TResult>> selector,
            string orderBy,
            bool isSortAscending = false,
            Expression<Func<TEntity, bool>>? predicate = null,
            Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>>? includes = null,
            bool ignoreQueryFilter = false);
        #endregion

        #region Any
        bool Any(Expression<Func<TEntity, bool>>? predicate = null, bool ignoreQueryFilter = false);

        Task<bool> AnyAsync(Expression<Func<TEntity, bool>>? predicate = null, bool ignoreQueryFilter = false);
        #endregion

        #region GetAll
        Task<IEnumerable<TEntity>> GetAllAsync(bool ignoreQueryFilter = false);
        Task<IEnumerable<TEntity>> GetAllAsync(Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>> includes);
        IQueryable<TEntity> GetAll();
        IEnumerable<TEntity> GetAll(Func<IQueryable<TEntity>, IQueryable<TEntity>> include = null);
        IQueryable<TEntity> GetAll(Expression<Func<TEntity, bool>> predicate);

        Task<IEnumerable<TEntity>> GetAllAsync(Expression<Func<TEntity, bool>> predicate,
            Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>>? orderBy = null,
            Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>>? includes = null, bool ignoreQueryFilter = false);

        Task<IEnumerable<TEntity>> GetAllAsync(
            string orderBy,
            bool isSortAscending = false,
            Expression<Func<TEntity, bool>>? predicate = null,
            Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>>? includes = null, bool ignoreQueryFilter = false);

        Task<PagedList<TEntity>> GetAllWithPaginationAsync(
            int page,
            int pageSize,
            Expression<Func<TEntity, bool>>? predicate = null,
            Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>>? orderBy = null,
            Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>>? includes = null, bool ignoreQueryFilter = false);

        Task<PagedList<TEntity>> GetAllWithPaginationAsync(int page, int pageSize);
        #endregion

        IQueryable<TEntity> GetQueryable(
    Expression<Func<TEntity, bool>>? predicate = null,
    Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>>? orderBy = null,
    Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>>? includes = null,
    bool ignoreQueryFilter = false);

        Task<int> GetCountAsync(Expression<Func<TEntity, bool>>? predicate = null);
        void Add(TEntity entity);
        Task AddAsync(TEntity entity);
        void AddRange(IEnumerable<TEntity> entities);
        void Update(TEntity entity);
        void UpdateRange(IEnumerable<TEntity> entities);
        void Delete(int id);
        Task AddRangeAsync(IEnumerable<TEntity> entities);
        void CreateOrUpdate(TEntity entity);
        Task<TEntity> GetByIdAsNoTrackingAsync<T>(T id, Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>>? includes = null, bool ignoreQueryFilter = false);
        Task<IEnumerable<TEntity>> GetAllAsTrackingAsync(Expression<Func<TEntity, bool>> predicate, Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>>? orderBy = null, Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>>? includes = null, bool ignoreQueryFilter = false);
        void DeleteRange(IEnumerable<TEntity> ids);
        Task<TEntity?> FindAsync(Expression<Func<TEntity, bool>> predicate);
        Task<PagedList<TEntity>> GetAllWithPaginationArrayIncludesAsync(int page,
                                                                        int pageSize,
                                                                        Expression<Func<TEntity, bool>> predicate = null,
                                                                        Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> orderBy = null,
                                                                        Expression<Func<TEntity, object>>[] includes = null, // Change to array
                                                                        bool ignoreQueryFilter = false);
        void DeleteRange(Expression<Func<TEntity, bool>> predicate);

        void Attach(TEntity entity);
    }
}
