
using System;
using System.Collections.Generic;
using CabiNet.Business.Services;
using CabiNet.Models.Entities;

namespace CabiNet.Presentation.Controllers
{
    public class ConsultationController
    {
        private readonly ConsultationService _service;
        private readonly int _doctorId;

        public ConsultationController(int doctorId)
        {
            if (doctorId <= 0)
                throw new ArgumentException("Utilisateur invalide.");

            _doctorId = doctorId;
            _service = new ConsultationService();
        }

        // Consultations personnelles.
        public List<Consultation> Load(
            DateTime day,
            string status,
            string keyword)
        {
            return _service.GetForDoctor(
                _doctorId, day, status, keyword);
        }

        // Vue globale avec filtres.
        public List<Consultation> LoadAll(
            DateTime day,
            string status,
            string keyword,
            int? doctorFilter,
            int? specialtyFilter)
        {
            return _service.GetAllConsultations(
                _doctorId,
                day,
                status,
                keyword,
                doctorFilter,
                specialtyFilter);
        }

        // Médecins disponibles pour le filtre.
        public List<User> LoadDoctors()
        {
            return _service.GetConsultationDoctors(_doctorId);
        }

        // Spécialités disponibles pour le filtre.
        public List<Specialty> LoadSpecialties()
        {
            return _service.GetConsultationSpecialties(_doctorId);
        }

        // Patients actifs.
        public List<Patient> LoadPatients()
        {
            return _service.GetActivePatients(_doctorId);
        }

        // Détail personnel.
        public Consultation Get(int id)
        {
            return _service.GetById(id, _doctorId);
        }

        // Détail global.
        public Consultation GetGlobal(int id)
        {
            return _service.GetByIdGlobal(id, _doctorId);
        }

        public Consultation StartFromAppointment(int appointmentId)
        {
            return _service.StartFromAppointment(
                appointmentId, _doctorId);
        }

        public int Create(Consultation item)
        {
            return _service.Create(item, _doctorId);
        }

        public void Update(Consultation item)
        {
            _service.UpdateDraft(item, _doctorId);
        }

        public void Complete(int id)
        {
            _service.Complete(id, _doctorId);
        }
    }
}
