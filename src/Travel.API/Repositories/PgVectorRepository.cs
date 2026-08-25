using Dapper;
using Npgsql;
using Travel.API.Models;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;
using static Microsoft.Extensions.Logging.EventSource.LoggingEventSource;

namespace Travel.API.Repositories
{
    public class PgVectorRepository : IPgVectorRepository
    {

        private readonly NpgsqlDataSource _dataSource;

        public PgVectorRepository(NpgsqlDataSource dataSource)
        {
            _dataSource = dataSource;
        }

        public async Task InsertTravel(TourPackage tourPackage, float[] embedding)
        {
            string embeddingColumn = embedding.Length switch
            {
                768 => "embedding_768",
                1536 => "embedding_1536",
                _ => throw new ArgumentException("Unsupported embedding length", nameof(embedding))
            };

            await using var connection = await _dataSource.OpenConnectionAsync();
            var command = connection.CreateCommand();
            command.CommandText = $@"
                INSERT INTO tour_packages (id, name, description, country,destination, duration_days, duration_nights, package_type, travel_style, price, currency, best_season, highlights, activities, accomodation, meals, transportation, suitable_for, {embeddingColumn})
                VALUES (@id, @name, @description, @country, @destination, @durationDays, @durationNights, @packageType, @travelStyle, @price, @currency, @bestSeason, @highlights, @activities, @accomodation, @meals, @transportation, @suitableFor, @embedding)";
            command.Parameters.AddWithValue("id", tourPackage.Id);
            command.Parameters.AddWithValue("name", tourPackage.Name);
            command.Parameters.AddWithValue("description", tourPackage.Description);
            command.Parameters.AddWithValue("country", tourPackage.Country);
            command.Parameters.AddWithValue("destination", tourPackage.Destination);
            command.Parameters.AddWithValue("durationDays", tourPackage.DurationDays);
            command.Parameters.AddWithValue("durationNights", tourPackage.DurationNights);
            command.Parameters.AddWithValue("packageType", tourPackage.PackageType);
            command.Parameters.AddWithValue("travelStyle", tourPackage.TravelStyle);
            command.Parameters.AddWithValue("price", tourPackage.Price);
            command.Parameters.AddWithValue("currency", tourPackage.Currency);
            command.Parameters.AddWithValue("bestSeason", tourPackage.BestSeason);
            command.Parameters.AddWithValue("highlights", tourPackage.Highlights);
            command.Parameters.AddWithValue("activities", tourPackage.Activities);
            command.Parameters.AddWithValue("accomodation", tourPackage.Accomodation);
            command.Parameters.AddWithValue("meals", tourPackage.Meals);
            command.Parameters.AddWithValue("transportation", tourPackage.Transportation);
            command.Parameters.AddWithValue("suitableFor", tourPackage.SuitableFor);
            command.Parameters.AddWithValue("embedding", embedding);
            await command.ExecuteNonQueryAsync();
        }

        public async Task<IEnumerable<TourPackage>> SearchByKeywordAsync(string keyword, int topK = 5, CancellationToken cancellationToken = default)
        {
            await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);
            var rows = await connection.QueryAsync(@"
                SELECT id, name, description, country, destination, duration_days, duration_nights, package_type, travel_style, price, currency, best_season, highlights, activities, accomodation, meals, transportation, suitable_for
                FROM tour_packages
                WHERE name ILIKE @keyword
                    OR description ILIKE @keyword
                    OR country ILIKE @keyword
                    OR destination ILIKE @keyword
                    OR best_season ILIKE @keyword
                    OR highlights ILIKE @keyword
                    OR activities ILIKE @keyword
                    OR accomodation ILIKE @keyword
                    OR meals ILIKE @keyword
                    OR transportation ILIKE @keyword
                    or suitable_for ILIKE @keyword
                    OR package_type ILIKE @keyword
                    OR travel_style ILIKE @keyword
                LIMIT @topK", new { keyword = $"%{keyword}%", topK });
            return rows.Select(MapToTravel);
        }

        public async Task<IEnumerable<TourPackage>> SearchByVectorAsync(float[] queryVector, int topK = 5, CancellationToken cancellationToken = default)
        {
            string embeddingColumn = queryVector.Length switch
            {
                768 => "embedding_768",
                1536 => "embedding_1536",
                _ => throw new ArgumentException("Unsupported embedding length", nameof(queryVector))
            };

            string sql = $@"
                SELECT id, name, description, country, duration_days, duration_nights, package_type, travel_style, price, currency, best_season, highlights, activities, accomodation, meals, transportation, suitable_for,
                    1 - ({embeddingColumn} <=> @queryVector::vector) AS similarity
                FROM tour_packages
                ORDER BY similarity DESC
                LIMIT @topK";

            await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);
            var result = await connection.QueryAsync(sql, new { queryVector, topK });
            return result.Select(MapToTravel);
        }

        public async Task<IEnumerable<TourPackage>> SearchHybridAsync(string keyword, float[] queryVector, int topK = 5, CancellationToken cancellationToken = default)
        {
            await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);
            string embeddingColumn = queryVector.Length switch
            {
                768 => "embedding_768",
                1536 => "embedding_1536",
                _ => throw new ArgumentException("Unsupported embedding length", nameof(queryVector))
            };
            string sql = $@"
                SELECT id, name, description, country,destination, duration_days, duration_nights, package_type, travel_style, price, currency, best_season, highlights, activities, accomodation, meals, transportation, suitable_for,
                    1 - ({embeddingColumn} <=> @queryVector::vector) AS similarity
                FROM tour_packages
               WHERE name ILIKE @keyword
                    OR description ILIKE @keyword
                    OR country ILIKE @keyword
                    OR destination ILIKE @keyword
                    OR best_season ILIKE @keyword
                    OR highlights ILIKE @keyword
                    OR activities ILIKE @keyword
                    OR accomodation ILIKE @keyword
                    OR meals ILIKE @keyword
                    OR transportation ILIKE @keyword
                    or suitable_for ILIKE @keyword
                    OR package_type ILIKE @keyword
                    OR travel_style ILIKE @keyword
                ORDER BY similarity DESC
                LIMIT @topK";
            var rows = await connection.QueryAsync(sql, new { queryVector, keyword = $"%{keyword}%", topK });
            return rows.Select(MapToTravel);
        }

       public async Task<IEnumerable<TourPackage>> GetAllTravelPackagesAsync(int pageSize, int pageNumber, CancellationToken cancellationToken = default)
        {
            int offset = (pageNumber - 1) * pageSize;
            string sql = @"
                SELECT id, name, description, country, destination, duration_days, duration_nights, package_type, travel_style, price, currency, best_season, highlights, activities, accomodation, meals, transportation, suitable_for
                FROM tour_packages
                ORDER BY name
                LIMIT @pageSize OFFSET @offset";

            await using var connection = await _dataSource.OpenConnectionAsync(cancellationToken);
            var rows = await connection.QueryAsync(sql, new { pageSize, offset });
           
            return rows.Select(MapToTravel);
        }

        private static TourPackage MapToTravel(dynamic x)
        {
            return new TourPackage(
                Id: (string)x.id,
                Name: (string)x.name,
                Description: (string)x.description,
                Destination: (string)x.destination,
                Country: (string)x.country,
                DurationDays: (int)x.duration_days,
                DurationNights: (int)x.duration_nights,
                PackageType: (string)x.package_type,
                TravelStyle: (string)x.travel_style,
                Price: (decimal)x.price,
                Currency: (string)x.currency,
                BestSeason: (string)x.best_season,
                Highlights: (string)x.highlights,
                Activities: (string)x.activities,
                Accomodation: (string)x.accomodation,
                Meals: (string)x.meals,
                Transportation: (string)x.transportation,
                SuitableFor: (string)x.suitable_for
            );
        }
    }
}
