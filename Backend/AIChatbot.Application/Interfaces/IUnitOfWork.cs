using System;
using System.Collections.Generic;
using System.Text;

namespace AIChatbot.Application.Interfaces
{
    public interface IUnitOfWork : IDisposable
    {
        IGenericRepository<T> Repository<T>() where T : class;

        Task<int> SaveChangesAsync(
            CancellationToken cancellationToken = default);
    }
}
