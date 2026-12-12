# CabiNet — Espaces Secrétaire médicale et Infirmière

Ce document décrit les deux rôles ajoutés au projet CabiNet. Ils complètent les espaces Administrateur et Médecin et respectent l'architecture existante : 4 couches, Entity Framework 6 et menus pilotés par les permissions.

---

## 1. Installation de la base de données

La chaîne de connexion se trouve dans `CabiNet.Presentation/App.config` :
`Data Source=localhost;Initial Catalog=CabiNet_DB;Integrated Security=True`.
La base est donc **locale à chaque PC** : vous ne pouvez pas accéder à celle de votre collègue. Chacun doit avoir sa propre copie de `CabiNet_DB`.

| Situation | Scripts à exécuter dans SSMS (dossier `Database/`) |
|---|---|
| **Recommandé** : votre collègue vous envoie son script | 1. Son script (SSMS → clic droit sur *CabiNet_DB* → *Tâches* → *Générer des scripts* → *Avancé* → « Types de données à inclure dans le script » = **Schéma et données**)<br>2. `01_Extension_Secretaire_Infirmiere.sql`<br>3. `02_Donnees_Demo.sql` (facultatif) |
| Vous n'avez pas sa base | 1. `00_CabiNet_Schema_Complet.sql` (schéma reconstruit à partir du code)<br>2. `01_Extension_Secretaire_Infirmiere.sql`<br>3. `02_Donnees_Demo.sql` (facultatif) |
| Votre collègue met à jour sa propre base | Elle exécute seulement `01_...` (puis `02_...` si elle le souhaite) |

Le script `01` est **idempotent** : il peut être relancé sans risque. Il ne modifie ni ne supprime aucune donnée existante.

Si votre SQL Server n'est pas l'instance par défaut (par exemple `.\SQLEXPRESS`), adaptez `Data Source` dans `App.config`.

### Comptes de démonstration (mots de passe à changer après la soutenance)

| Identifiant | Mot de passe | Rôle | Créé par |
|---|---|---|---|
| `secretaire` | `Secretaire@2026` | Secrétaire | script 01 |
| `infirmiere` | `Infirmiere@2026` | Infirmier | script 01 |
| `admin` | `Admin@2026` | Administrateur | script 00 uniquement |
| `medecin` | `Medecin@2026` | Médecin | script 00 uniquement |

---

## 2. Ce qui a été ajouté

### Espace Secrétariat (4 modules)

| Module | Fonctionnalités |
|---|---|
| **Accueil secrétariat** | 8 indicateurs du jour : RDV, attendus, en salle, terminés, absents/annulés, **taux d'occupation**, médecins disponibles, patients actifs. Affiche aussi les prochains RDV et la **salle d'attente avec le temps d'attente** (en rouge au-delà de 30 min). Actualisation automatique chaque minute. |
| **Gestion des patients** | Ajout, modification, **archivage** (suppression logique) et réactivation. Recherche multicritère. Affiche le prochain RDV et la dernière visite. Raccourci « Prendre rendez-vous ». |
| **Rendez-vous & disponibilités** | Agenda de **tous les médecins**. Créneaux libres/occupés/absence en couleur. Prise de RDV par double-clic sur un créneau libre. Report, confirmation, arrivée, absence, annulation motivée, **historique** de chaque RDV. |
| **Disponibilités des médecins** | Horaires hebdomadaires (plusieurs plages par jour, durée de créneau) et absences (congés, formations). |

### Espace Soins infirmiers (3 modules + surveillance temps réel)

| Module | Fonctionnalités |
|---|---|
| **Accueil infirmier** | Indicateurs : alertes critiques ou élevées, alertes non prises en charge, mes alertes, **constantes à prendre**, mesures du jour. Bandeau rouge s'il reste des alertes critiques. File des patients du jour, salle d'attente en premier. Actualisation toutes les 30 s. |
| **Suivi des patients** | Liste triée par **niveau de risque**. Cartes de constantes colorées (Normal / Hors seuil / Critique) avec **flèche de tendance**. Historique et **courbe** par constante. **Prise de constantes multiples**. Notes de soins et **transmissions d'équipe**. Alertes du patient. |
| **Alertes patients** | Toutes les alertes triées par priorité. **Prise en charge**, puis **clôture avec action réalisée** (tracée automatiquement en note de soins). |
| **Surveillance automatique** | Toutes les 20 s, une nouvelle alerte Critique ou Élevée ouvre une **fenêtre d'alerte avec signal sonore**, quel que soit l'écran ouvert. Un clic ouvre le suivi du patient. Le bouton « Notifications (n) » affiche le nombre de non-lues (pour tous les rôles). |

---

## 3. Règles de gestion (à présenter)

### Moteur de disponibilité des rendez-vous (`ReceptionAppointmentService`)
Un créneau est accepté **seulement si les 6 règles sont respectées**. En cas de refus, le motif précis est affiché en direct dans le formulaire :
1. le créneau n'est pas dans le passé ;
2. le médecin est actif et marqué disponible ;
3. le créneau est **entièrement compris dans une plage de travail** du médecin ce jour-là ;
4. il ne chevauche **aucune absence** du médecin ;
5. il ne chevauche **aucun RDV actif du médecin** (Planifié, Confirmé ou En salle) ;
6. **le patient n'a pas déjà un RDV au même moment**, tous médecins confondus.

Le bouton **« Prochains créneaux libres »** recherche jusqu'à 60 jours de créneaux qui respectent ces règles, en tenant compte de la durée demandée.

### Cycle de vie d'un rendez-vous
```
Planifié ──► Confirmé ──► En salle d'attente ──► Terminé (par le médecin)
   │            │               │
   ├────────────┴───────────────┴──► Annulé (motif obligatoire)
   └────────────┴──► Absent (seulement après l'heure prévue)
```
Règles complémentaires :
- l'arrivée ne peut être enregistrée que **le jour même** ; un retard de plus de 5 minutes est enregistré dans l'historique ;
- un RDV confirmé puis **reporté** repasse à « Planifié » pour être reconfirmé ;
- chaque action est historisée (table `AppointmentHistory` : qui, quand, quoi) ;
- un RDV peut être pris pour une personne sans dossier (nom et téléphone obligatoires). Le dossier est créé à son arrivée.

### Gestion des patients (`PatientManagementService`)
- Numéro de dossier **unique et automatique** au format `SC-AAAA-NNNNN`.
- **Détection des doublons probables** (même nom, même prénom, et même date de naissance ou même téléphone) avec demande de confirmation.
- Validation : nom/prénom (lettres), date de naissance (ni future ni plus de 130 ans), téléphone (format), e-mail (format).
- Normalisation : NOM en majuscules, Prénom capitalisé, e-mail en minuscules.
- **Patient mineur ⇒ contact d'urgence (responsable légal) obligatoire.**
- Pas de suppression physique : l'**archivage** conserve le dossier médical et **annule automatiquement les RDV futurs** dans une transaction, avec traçabilité.

### Suivi infirmier (`NursingService`)
- **Aucun seuil clinique n'est codé en dur.** Une constante est classée **Critique** si elle franchit une règle `AlertRules` de priorité Critical, **Hors seuil** si elle franchit une autre règle, **Normale** sinon. La classification s'affiche dès la saisie.
- Les constantes d'une même série sont **toutes horodatées identiquement** avant l'analyse. Les **règles combinées ET/OU** du moteur existant peuvent ainsi se déclencher, par exemple « FC > 110 ET TA systolique < 90 ⇒ suspicion d'état de choc ».
- **Niveau de risque du patient** : Critique ou Élevé selon la plus haute alerte ouverte, Surveillance s'il y a une alerte moyenne ou une constante hors seuil, Stable sinon.
- Saisie rétroactive limitée à 7 jours, jamais dans le futur. Une même constante ne peut être saisie qu'une fois par série.
- Notes de soins **non modifiables** (traçabilité). Les transmissions sont surlignées pour l'équipe suivante.
- Une alerte n'est **clôturée que par la personne qui l'a prise en charge**, avec un commentaire obligatoire.

### Sécurité
Chaque méthode de service **vérifie la permission en base** (`PermissionAuthorizationService.EnsurePermission`), pas seulement l'interface. Les boutons sont masqués selon les permissions du rôle. L'administrateur peut ajuster les droits dans « Gestion des permissions ».

---

## 4. Architecture des ajouts

```
CabiNet.Models
  Entities/  DoctorWorkingHours, DoctorAbsence, AppointmentHistory, NursingNote
  DTOs/      ReceptionData.cs (créneaux, lignes RDV, indicateurs, statuts)
             NursingData.cs   (constantes classées, alertes, file du jour, risque)
CabiNet.Data
  Context/CabiNetDbContext.cs  (+4 DbSet et leur mapping)
  Repositories/  PatientManagementRepository, ReceptionAppointmentRepository,
                 DoctorScheduleRepository, NursingRepository
CabiNet.Business/Services
  PatientManagementService, ReceptionAppointmentService (moteur de disponibilité),
  DoctorScheduleService, NursingService
CabiNet.Presentation
  Forms/        SecretaryDashboardForm, NurseDashboardForm, CriticalAlertPopupForm
  Controls/Reception/  ReceptionHomeControl, PatientsManagementControl, PatientEditorForm,
                       ReceptionAppointmentsControl, ReceptionAppointmentEditorForm,
                       DoctorScheduleControl
  Controls/Nursing/    NurseHomeControl, PatientFollowUpControl, VitalSignsEntryForm,
                       NursingNoteForm, NurseAlertsControl
  Infrastructure/      UiKit (styles partagés), ModuleNavigation (navigation entre modules)
Database/   00_CabiNet_Schema_Complet.sql, 01_Extension_Secretaire_Infirmiere.sql,
            02_Donnees_Demo.sql
```

Les nouveaux écrans s'enregistrent eux-mêmes grâce à l'attribut `[ModulePage]` du projet. Ils apparaissent dans le menu dès que le rôle possède la permission correspondante.

### Fichiers existants modifiés (changements minimes)
| Fichier | Modification |
|---|---|
| `Navigation/DashboardRouter.cs` | Ouvre les espaces Infirmier et Secrétaire. Routage par **nom** de rôle (avec ou sans accents), puis par identifiant en secours. |
| `Forms/RoleDashboardForm.cs` | Navigation entre modules (`OpenModuleByPermission`), badge « Notifications (n) » rafraîchi toutes les 30 s, icônes des nouveaux menus. |
| `Data/Context/CabiNetDbContext.cs` | Ajout de 4 `DbSet` et de leur mapping. Rien n'est modifié dans l'existant. |
| `Business/Services/MedicalAlertDetectionService.cs` | **Correction** : les notifications ne visaient que les rôles contenant « infirmier ». Un rôle nommé « Infirmière » ne recevait rien. Le filtre est maintenant « infirm ». |
| 4 fichiers `.csproj` | Déclaration des nouveaux fichiers. |

---

## 5. Points à vérifier sur votre PC

- **Compilation** : le code a été compilé et testé avec Mono, pas avec Visual Studio. Faites *Générer → Régénérer la solution* et signalez toute erreur éventuelle.
- **Contraintes de la base d'origine** : si la base de votre collègue impose des valeurs précises, une erreur SQL claire s'affichera à l'enregistrement. Cela peut concerner `Patients.Gender` (valeurs proposées : Homme / Femme / Autre) ou `Priority`. Il suffit alors d'aligner les valeurs.
- **Seuils d'alerte** : ceux insérés par le script 01 (et seulement si la table était vide) sont **indicatifs pour la démonstration**. Ils doivent être validés par un médecin.
