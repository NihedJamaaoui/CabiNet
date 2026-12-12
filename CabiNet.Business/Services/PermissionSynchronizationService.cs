
using System;
using System.Collections.Generic;
using CabiNet.Data.Repositories;
using CabiNet.Models.Entities;

namespace CabiNet.Business.Services
{
    public class PermissionSynchronizationService
    {
        private readonly PermissionRepository _repository;

        public PermissionSynchronizationService()
        {
            _repository = new PermissionRepository();
        }

        public int Synchronize(IEnumerable<Permission> permissions)
        {
            if (permissions == null)
                throw new ArgumentNullException("permissions");

            int insertedCount = 0;

            foreach (Permission permission in permissions)
            {
                if (permission == null)
                    continue;

                bool inserted =
                    _repository.InsertIfNotExists(permission);

                if (inserted)
                    insertedCount++;
            }

            return insertedCount;
        }
    }
}
