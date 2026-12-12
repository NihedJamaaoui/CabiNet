using System;
using System.Collections.Generic;

namespace CabiNet.Models.DTOs
{
    public class PatientMedicalRecordData
    {
        public int PatientId { get; set; }
        public string MedicalRecordNumber { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string Gender { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public string Address { get; set; }
        public string EmergencyContactName { get; set; }
        public string EmergencyContactPhone { get; set; }
        public List<PatientConsultationRow> Consultations { get; set; }
        public List<PatientMeasurementRow> Measurements { get; set; }
        public List<PatientAlertRow> Alerts { get; set; }
        public List<PatientObservationRow> Observations { get; set; }
        public List<PatientPrescriptionRow> Prescriptions { get; set; }

        public PatientMedicalRecordData()
        {
            Consultations = new List<PatientConsultationRow>();
            Measurements = new List<PatientMeasurementRow>();
            Alerts = new List<PatientAlertRow>();
            Observations = new List<PatientObservationRow>();
            Prescriptions = new List<PatientPrescriptionRow>();
        }
    }

    public class PatientConsultationRow
    {
        public int ConsultationId { get; set; }
        public DateTime ConsultationDate { get; set; }
        public string DoctorName { get; set; }
        public string SpecialtyName { get; set; }
        public string Reason { get; set; }
        public string Diagnosis { get; set; }
        public string Status { get; set; }
        public int? AppointmentId { get; set; }
    }

    public class PatientMeasurementRow
    {
        public long MeasurementId { get; set; }
        public DateTime RecordedAt { get; set; }
        public string MeasurementName { get; set; }
        public decimal Value { get; set; }
        public string Unit { get; set; }
        public string Notes { get; set; }
    }

    public class PatientAlertRow
    {
        public long MedicalAlertId { get; set; }
        public DateTime CreatedAt { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string Priority { get; set; }
        public string Status { get; set; }
    }

    public class PatientObservationRow
    {
        public int ObservationId { get; set; }
        public DateTime CreatedAt { get; set; }
        public string Type { get; set; }
        public string Content { get; set; }
        public string RecordedBy { get; set; }
    }

    public class PatientPrescriptionRow
    {
        public int PrescriptionId { get; set; }
        public DateTime CreatedAt { get; set; }
        public string DoctorName { get; set; }
        public string Status { get; set; }
        public string Instructions { get; set; }
        public string MedicationSummary { get; set; }
    }
}
