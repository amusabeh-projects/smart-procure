using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;
using SmartProcure.Infrastructure.Interfaces.Common;
using SmartProcure.Infrastructure.Persistence.DBContext;
using SmartProcure.Shared.Extensions;
using SmartProcure.Shared.Models;

namespace SmartProcure.Infrastructure.Persistence
{
    public class BaseRepository<TEntity> : IBaseRepository<TEntity> where TEntity : class
    {
        private readonly ApplicationDbContext _context;

        internal DbSet<TEntity> DbSet;

        public BaseRepository(ApplicationDbContext context)
        {
            _context = context;
            DbSet = _context.Set<TEntity>();
        }

        public async Task<TEntity> GetByIdAsync<T>(T id,
            Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>> includes = null, bool ignoreQueryFilter = false)
        {
            var query = DbSet.AsQueryable();

            if (includes != null)
            {
                query = includes(query);
            }
            Expression<Func<TEntity, bool>> lambda = Utilities.BuildLambdaForFindByKey<TEntity, T>(id);

            if (ignoreQueryFilter)
                query = query.IgnoreQueryFilters();
            return await query.SingleOrDefaultAsync(lambda);
        }

        public async Task<TEntity> GetByIdAsNoTrackingAsync<T>(T id,
            Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>> includes = null, bool ignoreQueryFilter = false)
        {
            var query = DbSet.AsQueryable().AsNoTracking();

            if (includes != null)
            {
                query = includes(query);
            }
            Expression<Func<TEntity, bool>> lambda = Utilities.BuildLambdaForFindByKey<TEntity, T>(id);

            if (ignoreQueryFilter)
                query = query.IgnoreQueryFilters();
            return await query.SingleOrDefaultAsync(lambda);
        }

        #region SingleOrDefault
        public async Task<TEntity> GetSingleOrDefaultAsync(bool ignoreQueryFilter = false)
        {
            var query = DbSet.AsQueryable();
            if (ignoreQueryFilter)
                query = query.IgnoreQueryFilters();

            return await query.SingleOrDefaultAsync();
        }

        public async Task<TEntity> GetSingleOrDefaultAsync(Expression<Func<TEntity, bool>> predicate,
            Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> orderBy = null,
            Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>> includes = null,
            bool ignoreQueryFilter = false)
        {
            var query = DbSet.AsQueryable();
            if (includes != null)
                query = includes(query);

            if (orderBy != null)
                query = orderBy(query);

            if (predicate != null)
                query = query.Where(predicate);

            if (ignoreQueryFilter)
                query = query.IgnoreQueryFilters();
            return await query.SingleOrDefaultAsync();
        }

        public async Task<TEntity> GetSingleOrDefaultAsync(
            string orderBy,
            bool isSortAscending = false,
            Expression<Func<TEntity, bool>> predicate = null,
            Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>> includes = null, bool ignoreQueryFilter = false)
        {
            var query = DbSet.AsQueryable();
            if (includes != null)
                query = includes(query);

            if (predicate != null)
                query = query.Where(predicate);

            if (!string.IsNullOrWhiteSpace(orderBy))
                return await query.SortBy(isSortAscending, orderBy).SingleOrDefaultAsync();

            if (ignoreQueryFilter)
                query = query.IgnoreQueryFilters();

            return await query.SingleOrDefaultAsync();
        }

        public async Task<TResult> GetSingleOrDefaultAsyncWithProjection<TResult>(Expression<Func<TEntity, TResult>> selector,
            bool ignoreQueryFilter = false)
        {
            var query = DbSet.AsQueryable();
            if (ignoreQueryFilter)
                query = query.IgnoreQueryFilters();

            return await query.Select(selector).SingleOrDefaultAsync();
        }

        public async Task<TResult> GetSingleOrDefaultAsyncWithProjection<TResult>(
            Expression<Func<TEntity, TResult>> selector,
            Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> orderBy = null,
            Expression<Func<TEntity, bool>> predicate = null,
            Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>> includes = null, bool ignoreQueryFilter = false)
        {
            var query = DbSet.AsQueryable();
            if (includes != null)
                query = includes(query);

            if (orderBy != null)
                query = orderBy(query);

            if (predicate != null)
                query = query.Where(predicate);

            if (ignoreQueryFilter)
                query = query.IgnoreQueryFilters();

            return await query.Select(selector).SingleOrDefaultAsync();
        }

        public async Task<TResult> GetSingleOrDefaultAsyncWithProjection<TResult>(
            Expression<Func<TEntity, TResult>> selector,
            string orderBy = null,
            bool isSortAscending = false,
            Expression<Func<TEntity, bool>> predicate = null,
            Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>> includes = null, bool ignoreQueryFilter = false)
        {
            var query = DbSet.AsQueryable();
            if (includes != null)
                query = includes(query);

            if (predicate != null)
                query = query.Where(predicate);

            if (!string.IsNullOrWhiteSpace(orderBy))
                return await query.SortBy(isSortAscending, orderBy).Select(selector).SingleOrDefaultAsync();

            if (ignoreQueryFilter)
                query = query.IgnoreQueryFilters();

            return await query.Select(selector).SingleOrDefaultAsync();
        }
        #endregion

        #region Single
        public async Task<TEntity> GetSingleAsync(bool ignoreQueryFilter = false)
        {
            var query = DbSet.AsQueryable();
            if (ignoreQueryFilter)
                query = query.IgnoreQueryFilters();

            return await query.SingleAsync();
        }

        public async Task<TEntity> GetSingleAsync(Expression<Func<TEntity, bool>> predicate,
            Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> orderBy = null,
            Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>> includes = null,
            bool ignoreQueryFilter = false)
        {
            var query = DbSet.AsQueryable();
            if (includes != null)
                query = includes(query);

            if (orderBy != null)
                query = orderBy(query);

            if (predicate != null)
                query = query.Where(predicate);

            if (ignoreQueryFilter)
                query = query.IgnoreQueryFilters();
            return await query.SingleAsync();
        }

        public async Task<TEntity> GetSingleAsync(
            string orderBy,
            bool isSortAscending = false,
            Expression<Func<TEntity, bool>> predicate = null,
            Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>> includes = null, bool ignoreQueryFilter = false)
        {
            var query = DbSet.AsQueryable();
            if (includes != null)
                query = includes(query);

            if (predicate != null)
                query = query.Where(predicate);

            if (!string.IsNullOrWhiteSpace(orderBy))
                return await query.SortBy(isSortAscending, orderBy).SingleAsync();

            if (ignoreQueryFilter)
                query = query.IgnoreQueryFilters();

            return await query.SingleAsync();
        }

        public async Task<TResult> GetSingleAsyncWithProjection<TResult>(Expression<Func<TEntity, TResult>> selector,
            bool ignoreQueryFilter = false)
        {
            var query = DbSet.AsQueryable();
            if (ignoreQueryFilter)
                query = query.IgnoreQueryFilters();

            return await query.Select(selector).SingleAsync();
        }

        public async Task<TResult> GetSingleAsyncWithProjection<TResult>(
            Expression<Func<TEntity, TResult>> selector,
            Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> orderBy = null,
            Expression<Func<TEntity, bool>> predicate = null,
            Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>> includes = null, bool ignoreQueryFilter = false)
        {
            var query = DbSet.AsQueryable();
            if (includes != null)
                query = includes(query);

            if (orderBy != null)
                query = orderBy(query);

            if (predicate != null)
                query = query.Where(predicate);

            if (ignoreQueryFilter)
                query = query.IgnoreQueryFilters();

            return await query.Select(selector).SingleAsync();
        }

        public async Task<TResult> GetSingleAsyncWithProjection<TResult>(
            Expression<Func<TEntity, TResult>> selector,
            string orderBy = null,
            bool isSortAscending = false,
            Expression<Func<TEntity, bool>> predicate = null,
            Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>> includes = null, bool ignoreQueryFilter = false)
        {
            var query = DbSet.AsQueryable();
            if (includes != null)
                query = includes(query);

            if (predicate != null)
                query = query.Where(predicate);

            if (!string.IsNullOrWhiteSpace(orderBy))
                return await query.SortBy(isSortAscending, orderBy).Select(selector).SingleOrDefaultAsync();

            if (ignoreQueryFilter)
                query = query.IgnoreQueryFilters();

            return await query.Select(selector).SingleOrDefaultAsync();
        }
        #endregion

        #region FirstOrDefault
        public async Task<TEntity> GetFirstOrDefaultAsync(bool ignoreQueryFilter = false)
        {
            var query = DbSet.AsQueryable().AsNoTracking();
            if (ignoreQueryFilter)
                query = query.IgnoreQueryFilters();

            return await query.FirstOrDefaultAsync();
        }

        public async Task<TEntity> GetFirstOrDefaultAsync(Expression<Func<TEntity, bool>> predicate,
            Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> orderBy = null,
            Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>> includes = null, bool ignoreQueryFilter = false)
        {
            var query = DbSet.AsQueryable();
            if (includes != null)
                query = includes(query);

            if (orderBy != null)
                query = orderBy(query);

            if (ignoreQueryFilter)
                query = query.IgnoreQueryFilters();

            return predicate == null ? await query.FirstOrDefaultAsync() :
                await query.FirstOrDefaultAsync(predicate);
        }

        public async Task<TEntity> GetFirstOrDefaultAsyncNoTracking(Expression<Func<TEntity, bool>> predicate,
            Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> orderBy = null,
            Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>> includes = null, bool ignoreQueryFilter = false)
        {
            var query = DbSet.AsQueryable().AsNoTracking();
            if (includes != null)
                query = includes(query);

            if (orderBy != null)
                query = orderBy(query);

            if (ignoreQueryFilter)
                query = query.IgnoreQueryFilters();

            return predicate == null ? await query.FirstOrDefaultAsync() :
                await query.FirstOrDefaultAsync(predicate);
        }

        public async Task<TEntity> GetFirstOrDefaultAsync(
            string orderBy,
            bool isSortAscending = false,
            Expression<Func<TEntity, bool>> predicate = null,
            Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>> includes = null, bool ignoreQueryFilter = false)
        {
            var query = DbSet.AsQueryable();
            if (includes != null)
                query = includes(query);

            if (predicate != null)
                query = query.Where(predicate);

            if (!string.IsNullOrWhiteSpace(orderBy))
                return await query.SortBy(isSortAscending, orderBy).FirstOrDefaultAsync();


            if (ignoreQueryFilter)
                query = query.IgnoreQueryFilters();

            return await query.FirstOrDefaultAsync();
        }

        public async Task<TResult> GetFirstOrDefaultAsyncWithProjection<TResult>(Expression<Func<TEntity, TResult>> selector,
            bool ignoreQueryFilter = false)
        {
            var query = DbSet.AsQueryable();
            if (ignoreQueryFilter)
                query = query.IgnoreQueryFilters();

            return await query.Select(selector).FirstOrDefaultAsync();
        }

        public async Task<TResult> GetFirstOrDefaultAsyncWithProjection<TResult>(
            Expression<Func<TEntity, TResult>> selector,
            Expression<Func<TEntity, bool>> predicate,
            Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> orderBy = null,
            Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>> includes = null,
            bool ignoreQueryFilter = false)
        {
            var query = DbSet.AsQueryable();
            if (includes != null)
                query = includes(query);

            if (orderBy != null)
                query = orderBy(query);

            if (predicate != null)
                query = query.Where(predicate);

            if (ignoreQueryFilter)
                query = query.IgnoreQueryFilters();

            return await query.Select(selector).FirstOrDefaultAsync();
        }

        public async Task<TResult> GetFirstOrDefaultAsyncWithProjection<TResult>(
            Expression<Func<TEntity, TResult>> selector,
            string orderBy,
            bool isSortAscending = false,
            Expression<Func<TEntity, bool>> predicate = null,
            Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>> includes = null,
            bool ignoreQueryFilter = false)
        {
            var query = DbSet.AsQueryable();
            if (includes != null)
                query = includes(query);

            if (predicate != null)
                query = query.Where(predicate);

            if (ignoreQueryFilter)
                query = query.IgnoreQueryFilters();

            return await query.Select(selector).FirstOrDefaultAsync();
        }
        #endregion

        #region Any
        public bool Any(Expression<Func<TEntity, bool>> predicate = null, bool ignoreQueryFilter = false)
        {
            IQueryable<TEntity> query = DbSet;
            if (ignoreQueryFilter)
                query = query.IgnoreQueryFilters();

            return predicate == null ? query.Any() : query.Any(predicate);
        }

        public async Task<bool> AnyAsync(Expression<Func<TEntity, bool>> predicate = null, bool ignoreQueryFilter = false)
        {
            IQueryable<TEntity> query = DbSet;
            if (ignoreQueryFilter)
                query = query.IgnoreQueryFilters();

            return predicate == null ? await query.AnyAsync() :
                await query.AnyAsync(predicate);
        }
        #endregion

        #region GetAll
        public async Task<IEnumerable<TEntity>> GetAllAsync(bool ignoreQueryFilter = false)
        {
            IQueryable<TEntity> query = DbSet.AsNoTracking();
            if (ignoreQueryFilter)
                query = query.IgnoreQueryFilters();

            return await query.ToListAsync();
        }

        public async Task<IEnumerable<TEntity>> GetAllAsync(Expression<Func<TEntity, bool>> predicate,
            Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> orderBy = null,
            Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>> includes = null, bool ignoreQueryFilter = false)
        {
            IQueryable<TEntity> query = DbSet.AsNoTracking();

            if (predicate != null)
                query = query.Where(predicate);

            if (includes != null)
                query = includes(query);

            if (orderBy != null)
                return await orderBy(query).ToListAsync();

            if (ignoreQueryFilter)
                query = query.IgnoreQueryFilters();

            return await query.ToArrayAsync();
        }

        public async Task<IEnumerable<TEntity>> GetAllAsync(Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>> includes = null)
        {
            IQueryable<TEntity> query = DbSet.AsNoTracking();

            if (includes != null)
                query = includes(query);

            return await query.ToArrayAsync();
        }

        public async Task<IEnumerable<TEntity>> GetAllAsTrackingAsync(Expression<Func<TEntity, bool>> predicate,
           Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> orderBy = null,
           Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>> includes = null, bool ignoreQueryFilter = false)
        {
            IQueryable<TEntity> query = DbSet;

            if (predicate != null)
                query = query.Where(predicate);

            if (includes != null)
                query = includes(query);

            if (orderBy != null)
                return await orderBy(query).ToListAsync();

            if (ignoreQueryFilter)
                query = query.IgnoreQueryFilters();

            return await query.ToArrayAsync();
        }

        public async Task<IEnumerable<TEntity>> GetAllAsync(
            string orderBy,
            bool isSortAscending = false,
            Expression<Func<TEntity, bool>> predicate = null,
            Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>> includes = null, bool ignoreQueryFilter = false)
        {
            IQueryable<TEntity> query = DbSet.AsNoTracking();

            if (predicate != null)
                query = query.Where(predicate);

            if (includes != null)
                query = includes(query);

            if (!string.IsNullOrWhiteSpace(orderBy))
                return query.SortBy(isSortAscending, orderBy);

            if (ignoreQueryFilter)
                query = query.IgnoreQueryFilters();

            return await query.ToListAsync();
        }

        public async Task<PagedList<TEntity>> GetAllWithPaginationAsync(int page, int pageSize)
        {
            IQueryable<TEntity> query = DbSet.AsNoTracking();
            return await query.ToPagedListAsync(page, pageSize);
        }

        public async Task<PagedList<TEntity>> GetAllWithPaginationAsync(
            int page,
            int pageSize,
            Expression<Func<TEntity, bool>> predicate = null,
            Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> orderBy = null,
            Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>> includes = null, bool ignoreQueryFilter = false)
        {
            IQueryable<TEntity> query = DbSet.AsNoTracking();

            if (predicate != null)
                query = query.Where(predicate);

            if (includes != null)
                query = includes(query);

            if (orderBy != null)
                query = orderBy(query);

            if (ignoreQueryFilter)
                query = query.IgnoreQueryFilters();

            return await query.ToPagedListAsync(page, pageSize);
        }
        #endregion

        public IQueryable<TEntity> GetQueryable(
    Expression<Func<TEntity, bool>> predicate = null,
    Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> orderBy = null,
    Func<IQueryable<TEntity>, IIncludableQueryable<TEntity, object>> includes = null,
    bool ignoreQueryFilter = false)
        {
            var query = DbSet.AsQueryable();

            // Apply includes (if any)
            if (includes != null)
            {
                query = includes(query);
            }

            // Apply the predicate (filtering condition)
            if (predicate != null)
            {
                query = query.Where(predicate);
            }

            // Apply ordering (if any)
            if (orderBy != null)
            {
                query = orderBy(query);
            }

            // Handle query filters (if ignored)
            if (ignoreQueryFilter)
            {
                query = query.IgnoreQueryFilters();
            }

            return query;
        }



        public async Task<int> GetCountAsync(Expression<Func<TEntity, bool>> predicate = null)
        {
            IQueryable<TEntity> query = DbSet.AsNoTracking();

            if (predicate != null)
                query = query.Where(predicate);

            return await query.CountAsync();
        }

        public void Add(TEntity entity)
        {
            DbSet.Add(entity);
        }
        public async Task AddAsync(TEntity entity)
        {
            await DbSet.AddAsync(entity);
        }
        public async Task AddRangeAsync(IEnumerable<TEntity> entities)
        {
            await DbSet.AddRangeAsync(entities);
        }

        public void AddRange(IEnumerable<TEntity> entities)
        {
            DbSet.AddRange(entities);
        }

        public void Update(TEntity entity)
        {
            DbSet.Attach(entity);
            _context.Entry(entity).State = EntityState.Modified;
        }

        public void CreateOrUpdate(TEntity entity)
        {
            DbSet.Update(entity);
        }

        public void Delete(int id)
        {
            var entity = DbSet.Find(id);
            DbSet.Remove(entity);
        }

        public void DeleteRange(IEnumerable<TEntity> entities)
        {
            DbSet.RemoveRange(entities);
        } 

        public void UpdateRange(IEnumerable<TEntity> entity)
        {
            if (entity != null)
            {
                DbSet.AttachRange(entity);
                DbSet.UpdateRange(entity);
            }

        }

        public IQueryable<TEntity> GetAll()
        {
            IQueryable<TEntity> query = DbSet.AsNoTracking();
            return query;
        }

        public IQueryable<TEntity> GetAll(Expression<Func<TEntity, bool>> predicate)
        {
            IQueryable<TEntity> query = DbSet.AsNoTracking();
            query = query.Where(predicate);
            return query;
        }
        public IEnumerable<TEntity> GetAll(Func<IQueryable<TEntity>, IQueryable<TEntity>> include = null)
        {
            IQueryable<TEntity> query = DbSet;

            if (include != null)
            {
                query = include(query);
            }

            return query.ToList();
        }

        public async Task<PagedList<TEntity>> GetAllWithPaginationArrayIncludesAsync(
                                                                                    int page,
                                                                                    int pageSize,
                                                                                    Expression<Func<TEntity, bool>> predicate = null,
                                                                                    Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> orderBy = null,
                                                                                    Expression<Func<TEntity, object>>[] includes = null,
                                                                                    bool ignoreQueryFilter = false)
        {
            IQueryable<TEntity> query = DbSet.AsNoTracking();

            if (includes != null)
            {
                foreach (var include in includes)
                {
                    query = query.Include(include);
                }
            }

            if (predicate != null)
                query = query.Where(predicate);

            if (orderBy != null)
                query = orderBy(query);

            if (ignoreQueryFilter)
                query = query.IgnoreQueryFilters();

            return await query.ToPagedListAsync(page, pageSize);
        }

        public async Task<TEntity?> FindAsync(Expression<Func<TEntity, bool>> predicate)
        {
            return await DbSet.FirstOrDefaultAsync(predicate);
        }

        public void DeleteRange(Expression<Func<TEntity, bool>> predicate)
        {
            var entities = _context.Set<TEntity>().Where(predicate).ToList();
            if (entities.Any())
            {
                _context.Set<TEntity>().RemoveRange(entities);
            }
        }

        public void Attach(TEntity entity)
        {
            DbSet.Attach(entity);
        }
    }
}
