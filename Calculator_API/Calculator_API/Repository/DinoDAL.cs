using Calculator_API.Data;
using Calculator_API.IRepository;
using Microsoft.EntityFrameworkCore;
using Calculator_API.Models;

namespace Calculator_API.Repository
{
    // ---------------------------------------------------------------------
    // DinoDAL
    //
    // Purpose: Data Access Layer (DAL) for all dinosaur-related database
    // operations.
    //
    // Layering (cheat sheet):
    // Controller -> receives requests and builds response DTOs.
    // DinoDAL -> reads/writes data using EF Core.
    // Database -> stores BreedingLines, Dinosaurs, Stats, and MutatedStats.
    //
    // This class is responsible for database communication.
    // It does not handle HTTP requests.
    //
    // NOTE:
    // Most methods return entities and let the controller build the API
    // response DTOs. The exception is AddDinosaurToBreedingLine, which
    // returns a SaveDinosaursResponse (Status, StatusCode, Message, Data)
    // so it can report validation and save failures back to the controller.
    // ---------------------------------------------------------------------
    public class DinoDAL : IDino
    {
        #region Constructor

        // Database context used for all EF Core database operations.
        private readonly CalculatorContext context;

        // Application configuration.
        // Currently not used inside this class but remains available
        // for future settings and dependency injection requirements.
        private readonly IConfiguration _config;

        // ASP.NET dependency injection automatically provides the
        // database context and configuration during application startup.
        public DinoDAL(CalculatorContext Context, IConfiguration config)
        {
            context = Context;
            _config = config;
        }

        #endregion

        #region Get All BreedingLines Method

        /// <summary>
        /// Returns every breeding line currently stored in the database.
        /// </summary>
        /// <remarks>
        /// AsNoTracking() tells EF Core not to track these entities because
        /// they are only being read, not modified. This improves performance
        /// and uses less memory.
        /// </remarks>
        /// <returns>
        /// A <see cref="List{T}"/> of <see cref="BreedingLine"/> entities.
        /// Empty if no breeding lines exist.
        /// </returns>
        public List<BreedingLine> GetAllBreedingLines()
        {
            try
            {
                // Return entities directly because the interface requires
                // List<BreedingLine>. Conversion to DTOs happens later
                // inside the controller.
                return context.BreedingLines.AsNoTracking().ToList();
            }
            catch (Exception ex)
            {
                // Log the actual exception and allow it to continue
                // up the stack for higher-level handling.
                Console.WriteLine("GetAllBreedingLines --- " + ex.Message);
                throw;
            }
        }

        #endregion

        #region Get all Dinosaurs in a single BreedingLine by ID

        /// <summary>
        /// Returns all dinosaurs that belong to a specific breeding line.
        /// </summary>
        /// <remarks>
        /// Related entities are loaded using Include() (eager loading) so
        /// the caller receives complete dinosaur information without
        /// additional queries: BreedingLine, Stats, MutatedStats, Father,
        /// and Mother.
        ///
        /// This query does not use AsNoTracking(), so the loaded entities
        /// are tracked by the DbContext.
        /// </remarks>
        /// <param name="breedingLineId">
        /// Primary key of the breeding line to search.
        /// </param>
        /// <returns>
        /// A <see cref="List{T}"/> of <see cref="Dinosaur"/> objects, or
        /// <c>null</c> if no dinosaurs were found for the breeding line.
        /// </returns>
        public List<Dinosaur> GetDinosaursByBreedingLine(int breedingLineId)
        {
            // Initialize the List<Dinosaur> object so that it is
            // accessible across the method and we don't forget
            // to initialize it later.
            List<Dinosaur> dinosaurList = new List<Dinosaur>();

            try
            {
                // Build a query that loads:
                //
                // BreedingLine   -> breeding line details
                // Stats          -> base stat values
                // MutatedStats   -> mutation stat values
                // Father         -> father dinosaur information
                // Mother         -> mother dinosaur information
                //
                // Include() performs eager loading so these related
                // entities are retrieved in the same database operation.
                var dinosaurs = context.Dinosaurs
                    .Include(d => d.BreedingLine)
                    .Include(d => d.Stats)
                    .Include(d => d.MutatedStats)
                    .Include(d => d.Father)
                    .Include(d => d.Mother)
                    .Where(d => d.BreedingLineId == breedingLineId)
                    .ToList();

                // Defensive check before processing the collection.
                // ToList() never returns null (an empty result is an empty
                // list), but this is kept on purpose to be cautious.
                if (dinosaurs != null)
                {
                    foreach (var dinosaur in dinosaurs)
                    {
                        // Create a new Dinosaur object and copy the data.
                        //
                        // NOTE:
                        // Only the Dinosaur object itself is new. The related
                        // objects (BreedingLine, Stats, MutatedStats, Father,
                        // and Mother) are the same instances EF Core loaded
                        // and is tracking, so they are not copies.
                        Dinosaur currentDinosaur = new Dinosaur()
                        {
                            DinosaurId = dinosaur.DinosaurId,
                            BreedingLineId = dinosaur.BreedingLineId,
                            BreedingLine = dinosaur.BreedingLine,
                            DinosaurName = dinosaur.DinosaurName,
                            Species = dinosaur.Species,
                            Gender = dinosaur.Gender,
                            Generation = dinosaur.Generation,
                            StatsId = dinosaur.StatsId,
                            Stats = dinosaur.Stats,
                            MutatedStatsId = dinosaur.MutatedStatsId,
                            MutatedStats = dinosaur.MutatedStats,
                            Mutated = dinosaur.Mutated,
                            AquaticDino = dinosaur.AquaticDino,
                            FatherId = dinosaur.FatherId,
                            Father = dinosaur.Father,
                            MotherId = dinosaur.MotherId,
                            Mother = dinosaur.Mother
                        };

                        dinosaurList.Add(currentDinosaur);
                    }
                }

                // The DAL's convention is to return null when no dinosaurs
                // exist for the breeding line.
                if (dinosaurList.Count == 0)
                {
                    return null;
                }
            }
            catch (Exception ex)
            {
                // Log the exception and allow higher layers to decide
                // how to handle the error.
                Console.WriteLine($"GetAllDinosaursByBreedingLineId -- {ex.Message}");
                throw;
            }

            return dinosaurList;
        }

        #endregion

        #region Get Stats for a single Dinosaur by StatsId

        /// <summary>
        /// Retrieves a Stats record using its primary key.
        /// </summary>
        /// <param name="statsId">
        /// ID of the desired Stats record.
        /// </param>
        /// <returns>
        /// A populated <see cref="Stats"/> object containing the base
        /// stat values: Health, Stamina, Oxygen, Food, Water, Weight,
        /// Melee, and MovementSpeed.
        /// </returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown when no Stats record exists for the given StatsId.
        /// </exception>
        public Stats GetStatsById(int statsId)
        {
            // Initialize the stats object so that it is accessible
            // across the method and we don't forget to initialize
            // it later.
            var stats = new Stats();

            try
            {
                // Search for the matching stats record.
                // FirstOrDefault() returns null if no record exists.
                var dinosaurStats = context.Stats
                    .Where(s => s.StatsId == statsId)
                    .FirstOrDefault();

                // If nothing was found, throw an InvalidOperationException.
                // The catch block below logs it and rethrows it so a
                // higher layer can handle it.
                if (dinosaurStats == null)
                {
                    throw new InvalidOperationException(
                        $"Stats record with {statsId} was not found");
                }

                // Copy the database entity into a new Stats object.
                stats = new Stats()
                {
                    StatsId = dinosaurStats.StatsId,
                    Health = dinosaurStats.Health,
                    Stamina = dinosaurStats.Stamina,
                    Oxygen = dinosaurStats.Oxygen,
                    Food = dinosaurStats.Food,
                    Water = dinosaurStats.Water,
                    Weight = dinosaurStats.Weight,
                    Melee = dinosaurStats.Melee,
                    MovementSpeed = dinosaurStats.MovementSpeed
                };
            }
            // Catches both the "not found" exception above and any
            // unforeseen database error. Log it, then rethrow.
            //
            // A bare "throw;" rethrows the original exception and keeps
            // its stack trace, so higher layers see the real cause.
            catch (Exception ex)
            {
                Console.WriteLine("GetStatsById --- " + ex.Message);
                throw;
            }

            return stats;
        }

        #endregion

        #region Get MutatedStats for a single Dinosaur by Id

        /// <summary>
        /// Retrieves a MutatedStats record using its primary key.
        /// </summary>
        /// <remarks>
        /// NOTE: This method is not declared on the IDino interface, so
        /// it can only be called through DinoDAL directly.
        /// </remarks>
        /// <param name="mutatedStatsId">
        /// ID of the desired MutatedStats record.
        /// </param>
        /// <returns>
        /// A populated <see cref="MutatedStats"/> object containing the
        /// mutated stat values: Health, Stamina, Oxygen, Food, Water,
        /// Weight, Melee, and MovementSpeed.
        /// </returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown when no MutatedStats record exists for the given ID.
        /// </exception>
        public MutatedStats GetMutatedStatsById(int mutatedStatsId)
        {
            // Initialize the mutatedStats object so that it is accessible
            // across the method and we don't forget to initialize
            // it later.
            var mutatedStats = new MutatedStats();

            try
            {
                // Search for the matching MutatedStats record.
                // FirstOrDefault() returns null if no record exists.
                var dinosaurMutatedStats = context.MutatedStats
                    .Where(s => s.MutatedStatsId == mutatedStatsId)
                    .FirstOrDefault();

                // If nothing was found, throw an InvalidOperationException.
                // The catch block below logs it and rethrows it so a
                // higher layer can handle it.
                if (dinosaurMutatedStats == null)
                {
                    throw new InvalidOperationException(
                        $"MutatedStats record with {mutatedStatsId} was not found");
                }

                // Copy the database entity into a new MutatedStats object.
                mutatedStats = new MutatedStats()
                {
                    MutatedStatsId = dinosaurMutatedStats.MutatedStatsId,
                    Health = dinosaurMutatedStats.Health,
                    Stamina = dinosaurMutatedStats.Stamina,
                    Oxygen = dinosaurMutatedStats.Oxygen,
                    Food = dinosaurMutatedStats.Food,
                    Water = dinosaurMutatedStats.Water,
                    Weight = dinosaurMutatedStats.Weight,
                    Melee = dinosaurMutatedStats.Melee,
                    MovementSpeed = dinosaurMutatedStats.MovementSpeed
                };
            }
            // Catches both the "not found" exception above and any
            // unforeseen database error. Log it, then rethrow.
            //
            // A bare "throw;" rethrows the original exception and keeps
            // its stack trace, so higher layers see the real cause.
            catch (Exception ex)
            {
                Console.WriteLine("GetMutatedStatsById --- " + ex.Message);
                throw;
            }

            return mutatedStats;
        }

        #endregion

        #region Post new Dinosaur to an existing BreedingLine

        /// <summary>
        /// Adds a new dinosaur (along with its Stats and MutatedStats)
        /// to an existing breeding line.
        /// </summary>
        /// <remarks>
        /// Process:
        /// 1. Validate required data.
        /// 2. Create Dinosaur, Stats, and MutatedStats entities.
        /// 3. Add them to EF Core.
        /// 4. Save everything to the database.
        /// 5. Return the newly created IDs and dinosaur information.
        ///
        /// EF Core automatically inserts Stats and MutatedStats because
        /// they are attached to the new Dinosaur entity.
        ///
        /// Failures are reported through the response object instead of
        /// being thrown:
        /// 200 = dinosaur added
        /// 400 = Stats or MutatedStats missing from the model
        /// 500 = unexpected error while saving
        /// </remarks>
        /// <param name="dinosaur">
        /// Registration model containing the dinosaur information, Stats,
        /// and MutatedStats.
        /// </param>
        /// <returns>
        /// A <see cref="SaveDinosaursResponse"/> with the result, status
        /// code, message, and (on success) the new dinosaur's data
        /// including database-generated IDs.
        /// </returns>
        public async Task<SaveDinosaursResponse> AddDinosaurToBreedingLine(
            DinosaurRegistrationModel dinosaur)
        {
            // Initialize the response object so that it is accessible
            // across the method and we don't forget to initialize
            // it later.
            SaveDinosaursResponse response = new();

            // Stats and MutatedStats are required because the Dinosaur
            // entity depends on them for its foreign key relationships.
            if (dinosaur.Stats == null || dinosaur.MutatedStats == null)
            {
                response.Status = false;
                response.StatusCode = 400;
                response.Message = "Stats and MutatedStats are required";
                return response;
            }

            try
            {
                // Build a new Dinosaur entity using values
                // from the registration model.
                var newDinosaur = new Dinosaur
                {
                    BreedingLineId = dinosaur.BreedingLineId,
                    DinosaurName = dinosaur.DinosaurName,
                    Species = dinosaur.Species,
                    Gender = dinosaur.Gender,
                    Generation = dinosaur.Generation,
                    Mutated = dinosaur.Mutated,
                    AquaticDino = dinosaur.AquaticDino,
                    FatherId = dinosaur.FatherId,
                    MotherId = dinosaur.MotherId,

                    // Create the dinosaur's base stats record.
                    Stats = new Stats
                    {
                        Health = dinosaur.Stats.Health,
                        Stamina = dinosaur.Stats.Stamina,
                        Oxygen = dinosaur.Stats.Oxygen,
                        Food = dinosaur.Stats.Food,
                        Water = dinosaur.Stats.Water,
                        Weight = dinosaur.Stats.Weight,
                        Melee = dinosaur.Stats.Melee,
                        MovementSpeed = dinosaur.Stats.MovementSpeed
                    },

                    // Create the dinosaur's mutation stats record.
                    MutatedStats = new MutatedStats
                    {
                        Health = dinosaur.MutatedStats.Health,
                        Stamina = dinosaur.MutatedStats.Stamina,
                        Oxygen = dinosaur.MutatedStats.Oxygen,
                        Food = dinosaur.MutatedStats.Food,
                        Water = dinosaur.MutatedStats.Water,
                        Weight = dinosaur.MutatedStats.Weight,
                        Melee = dinosaur.MutatedStats.Melee,
                        MovementSpeed = dinosaur.MutatedStats.MovementSpeed
                    }
                };

                // Mark the dinosaur and all attached child entities
                // for insertion into the database.
                context.Dinosaurs.Add(newDinosaur);

                // SaveChangesAsync performs the actual INSERT statements.
                //
                // Once this completes, EF Core updates the entity with
                // its database-generated primary keys.
                await context.SaveChangesAsync();

                // Set the values of the response object for a success.
                response.Status = true;
                response.StatusCode = 200;

                response.Message =
                    $"{newDinosaur.DinosaurName} was added successfully.";

                // Build the response object using the newly created entity.
                response.Data = new DinosaurData
                {
                    DinosaurId = newDinosaur.DinosaurId,
                    BreedingLineId = newDinosaur.BreedingLineId,
                    DinosaurName = newDinosaur.DinosaurName,
                    Species = newDinosaur.Species,
                    Gender = newDinosaur.Gender,
                    Generation = newDinosaur.Generation,
                    StatsId = newDinosaur.StatsId,
                    MutatedStatsId = newDinosaur.MutatedStatsId,
                    Mutated = newDinosaur.Mutated,
                    AquaticDino = newDinosaur.AquaticDino,
                    FatherId = newDinosaur.FatherId,
                    MotherId = newDinosaur.MotherId
                };

                // Debug output: print the database-generated IDs to the
                // console. SaveChangesAsync has already completed at this
                // point, so these IDs now exist.
                Console.WriteLine($"DinosaurId: {newDinosaur.DinosaurId}");
                Console.WriteLine($"StatsId: {newDinosaur.StatsId}");
                Console.WriteLine($"MutatedStatsId: {newDinosaur.MutatedStatsId}");
            }
            // Catches any unforeseen error. Instead of throwing, this
            // method reports the failure through the response object.
            catch (Exception ex)
            {
                // Log the full exception details for debugging and return
                // a generic error message to the caller.
                Console.WriteLine($"AddDinosaurToBreedingLine -- {ex}");

                response.Status = false;
                response.StatusCode = 500;
                response.Message = $"An error occurred while adding the dinosaur";
            }

            return response;
        }

        #endregion
    }
}
