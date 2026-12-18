# Clase 3 - Matriz entidad/controlador/servicio/datos/vista/prueba

| Entidad | Controlador | Servicio | Acceso EF | Vista | Prueba |
|---|---|---|---|---|---|
| ApplicationUser | Account/Profile | Identity/UserManager | ApplicationDbContext | Account/Profile | Recuperación/aislamiento |
| AccountRecoveryRequest | Account/AdminRecovery | AccountRecoveryService | EF Core | AccountRecovery/AdminRecovery | AccountRecoveryStatusTests |
| Goal | Goals | GoalService | EF Core | Goals | DataIsolation/Authorization/Progress |
| GoalInvitation/Participant | GoalInvitations/Goals | GoalInvitationService | EF Core | Goals | GoalInvitationServiceTests |
| Milestone | Milestones | MilestoneService | EF Core | Milestones | GoalProgressCalculatorTests |
| JournalEntry | Journal | JournalService | EF Core | Journal | DataIsolationTests |
| MemoryBook/ImageAsset | MemoryBooks/Media/Profile | MemoryBookService/ImageService | EF Core/POSTGRES BYTEA | MemoryBooks/Media/Profile | ImageProcessingTests |
| SharedJourney/Member | SharedJourneys | SharedJourneyService | EF Core | SharedJourneys | DataIsolationTests |
| TimeCapsule | TimeCapsules | TimeCapsuleService | EF Core | TimeCapsules | TimeCapsuleServiceTests |

Las operaciones selladas o inmutables no ofrecen CRUD libre cuando el ciclo de vida lo prohíbe.
