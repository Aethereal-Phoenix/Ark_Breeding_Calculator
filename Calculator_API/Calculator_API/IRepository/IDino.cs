using Calculator_API.Models;
using Calculator_API.Data;

namespace Calculator_API.IRepository
{
    // ---------------------------------------------------------------------
    // IDino
    //
    // Purpose: Defines all dinosaur-related database operations that must
    // be implemented by the DinoDAL.
    //
    // Layering (cheat sheet):
    //
    // Controller -> calls methods from this interface
    // IDino -> defines what operations are available
    // DinoDAL -> provides the actual database implementation
    //
    // Using an interface allows dependency injection and makes unit
    // testing easier because a mock repository can be substituted for
    // the real database repository.
    //
    // NOTE:
    // DinoDAL also contains GetMutatedStatsById, which is not declared
    // here. It can only be called through DinoDAL directly, not through
    // this interface.
    // ---------------------------------------------------------------------
    public interface IDino
    {
        /// <summary>
        /// Retrieves every BreedingLine currently stored in the database.
        /// </summary>
        /// <remarks>
        /// Used by the controller when building the GetAllBreedingLines
        /// API response. The controller converts these entities into
        /// BreedingLineData DTOs before sending them to the caller.
        /// </remarks>
        /// <returns>
        /// A <see cref="List{T}"/> of <see cref="BreedingLine"/> entities.
        /// Empty if no breeding lines exist.
        /// </returns>
        public List<BreedingLine> GetAllBreedingLines();

        /// <summary>
        /// Retrieves all Dinosaurs that belong to a specific BreedingLine.
        /// </summary>
        /// <remarks>
        /// Each returned dinosaur has its related data already loaded:
        /// BreedingLine, Stats, MutatedStats, Father, and Mother.
        ///
        /// Used by the controller when building the
        /// GetAllDinosaursByBreedingLineId API response.
        /// </remarks>
        /// <param name="breedingLineId">
        /// Primary key of the BreedingLine being searched.
        /// </param>
        /// <returns>
        /// A <see cref="List{T}"/> of <see cref="Dinosaur"/> entities in
        /// the specified BreedingLine, or <c>null</c> if the BreedingLine
        /// has no dinosaurs (this is the DAL's convention instead of
        /// returning an empty list).
        /// </returns>
        public List<Dinosaur> GetDinosaursByBreedingLine(int breedingLineId);

        /// <summary>
        /// Retrieves the Stats record that matches a specific StatsId.
        /// </summary>
        /// <remarks>
        /// Stats contain a dinosaur's base values: Health, Stamina,
        /// Oxygen, Food, Water, Weight, Melee, and MovementSpeed.
        /// </remarks>
        /// <param name="statsId">
        /// Primary key of the Stats record to retrieve.
        /// </param>
        /// <returns>
        /// A populated <see cref="Stats"/> object containing the
        /// dinosaur's base stat values.
        /// </returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown when no Stats record exists for the given StatsId.
        /// </exception>
        public Stats GetStatsById(int statsId);

        /// <summary>
        /// Adds a new Dinosaur, along with its Stats and MutatedStats,
        /// to an existing BreedingLine.
        /// </summary>
        /// <remarks>
        /// Failures are reported through the returned response object
        /// (Status, StatusCode, Message) instead of being thrown:
        ///
        /// 200 = dinosaur added
        /// 400 = Stats or MutatedStats were missing from the model
        /// 500 = unexpected error while saving
        /// </remarks>
        /// <param name="dinosaur">
        /// Registration model containing the dinosaur information, base
        /// Stats, and MutatedStats needed to create all related records.
        /// </param>
        /// <returns>
        /// A <see cref="SaveDinosaursResponse"/> containing the operation
        /// result, status code, message, and the newly created dinosaur
        /// data (including database-generated IDs) on success.
        /// </returns>
        public Task<SaveDinosaursResponse> AddDinosaurToBreedingLine(DinosaurRegistrationModel dinosaur);
    }
}
