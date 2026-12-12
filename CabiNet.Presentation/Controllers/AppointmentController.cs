using System;
using System.Collections.Generic;
using CabiNet.Business.Services;
using CabiNet.Models.Entities;

namespace CabiNet.Presentation.Controllers
{
    /// <summary>Contrôleur de présentation : transmet les actions de l'écran au service.</summary>
    public class AppointmentController
    {
        private readonly int _currentUserId;
        private readonly AppointmentService _service;

        public AppointmentController(int currentUserId)
        {
            if (currentUserId <= 0)
                throw new ArgumentException("Utilisateur invalide.");

            _currentUserId = currentUserId;
            _service = new AppointmentService();
        }

        public List<Appointment> GetForDay(DateTime day, string status, string keyword)
        {
            return _service.GetForDoctor(_currentUserId, day, status, keyword);
        }

        public int Create(Appointment appointment)
        {
            return _service.Create(appointment, _currentUserId);
        }

        public void Update(Appointment appointment)
        {
            _service.Update(appointment, _currentUserId);
        }

        public void ChangeStatus(int appointmentId, string status)
        {
            _service.ChangeStatus(appointmentId, _currentUserId, status);
        }
    }
}
