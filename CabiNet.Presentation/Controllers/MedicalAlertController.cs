
using System;
using System.Collections.Generic;
using CabiNet.Business.Services;
using CabiNet.Models.Entities;

namespace CabiNet.Presentation.Controllers
{
    public sealed class MedicalAlertController
    {
        private readonly int _userId;
        private readonly MedicalAlertWorkflowService _service;

        public MedicalAlertController(int userId)
        {
            if (userId <= 0)
                throw new ArgumentException("Session invalide.");

            _userId = userId;
            _service = new MedicalAlertWorkflowService();
        }

        public List<MedicalAlert> Load(int patientId)
        {
            return _service.GetForPatient(_userId, patientId);
        }

        public void Take(long id)
        {
            _service.TakeOwnership(id, _userId);
        }

        public void Close(long id)
        {
            _service.Close(id, _userId);
        }
    }
}
