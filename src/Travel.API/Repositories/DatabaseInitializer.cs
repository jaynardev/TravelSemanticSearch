using Npgsql;

namespace Travel.API.Database
{
    public static class DatabaseInitializer
    {
        public static async Task InitializeAsync(NpgsqlDataSource dataSource)
        {
            await using var connection = await dataSource.OpenConnectionAsync();

            // Enable pgvector extension
            await EnablePgVectorExtensionAsync(connection);

            // Create tour_packages table
            await CreateTourPackagesTableAsync(connection);

            // Create indexes for better performance
            await CreateIndexesAsync(connection);
        }

        private static async Task EnablePgVectorExtensionAsync(NpgsqlConnection connection)
        {
            await using var cmd = connection.CreateCommand();
            cmd.CommandText = "CREATE EXTENSION IF NOT EXISTS vector;";
            await cmd.ExecuteNonQueryAsync();
            Console.WriteLine("✓ pgvector extension enabled");
        }

        private static async Task CreateTourPackagesTableAsync(NpgsqlConnection connection)
        {
            await using var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                CREATE TABLE IF NOT EXISTS tour_packages (
                    id VARCHAR(50) PRIMARY KEY,
                    name VARCHAR(255) NOT NULL,
                    description TEXT,
                    country VARCHAR(100),
                    destination VARCHAR(255),
                    duration_days INTEGER,
                    duration_nights INTEGER,
                    package_type VARCHAR(100),
                    travel_style VARCHAR(100),
                    price DECIMAL(10, 2),
                    currency VARCHAR(10),
                    best_season VARCHAR(100),
                    highlights TEXT,
                    activities TEXT,
                    accomodation TEXT,
                    meals TEXT,
                    transportation TEXT,
                    suitable_for TEXT,
                    embedding_768 vector(768),
                    embedding_1536 vector(1536),
                    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
                    updated_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
                );";

            await cmd.ExecuteNonQueryAsync();
            Console.WriteLine("✓ tour_packages table created or already exists");
        }

        private static async Task CreateIndexesAsync(NpgsqlConnection connection)
        {
            var indexes = new Dictionary<string, string>
            {
                ["idx_tour_packages_id"] = "CREATE INDEX IF NOT EXISTS idx_tour_packages_id ON tour_packages(id);"
            };

            foreach (var (indexName, indexSql) in indexes)
            {
                try
                {
                    await using var cmd = connection.CreateCommand();
                    cmd.CommandText = indexSql;
                    await cmd.ExecuteNonQueryAsync();
                    Console.WriteLine($"✓ Index {indexName} created or already exists");
                }
                catch (PostgresException ex) when (ex.SqlState == "42704")
                {
                    // Extension not available - skip vector indexes
                    Console.WriteLine($"⚠ Skipping index {indexName}: {ex.Message}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"⚠ Warning: Could not create index {indexName}: {ex.Message}");
                }
            }
        }

        public static async Task SeedSampleDataAsync(NpgsqlDataSource dataSource)
        {
            await using var connection = await dataSource.OpenConnectionAsync();

            // Check if data already exists
            await using var checkCmd = connection.CreateCommand();
            checkCmd.CommandText = "SELECT COUNT(*) FROM tour_packages;";
            var count = (long)(await checkCmd.ExecuteScalarAsync() ?? 0L);

            if (count > 0)
            {
                Console.WriteLine($"✓ Database already contains {count} tour packages");
                return;
            }

            // Insert sample data
            await using var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                INSERT INTO tour_packages (
                    id, name, description, country, destination, duration_days, duration_nights,
                    package_type, travel_style, price, currency, best_season, highlights,
                    activities, accomodation, meals, transportation, suitable_for
                ) VALUES
                (
                    'TP00001',
                    'Discover India Heritage Escape 0001',
                    'Enjoy a 3-day budget holiday covering Jaipur, Jodhpur, Udaipur, Jaisalmer. This heritage tour is suitable for travelers interested in city walking tour, scenic drive, with 3-star hotels, breakfast, and private transfers.',
                    'India',
                    'Jaipur, Jodhpur, Udaipur, Jaisalmer',
                    3,
                    2,
                    'Heritage',
                    'Budget',
                    1402.00,
                    'USD',
                    'October to March',
                    'Jaipur sightseeing; Local cuisine',
                    'city walking tour; scenic drive',
                    '3-star hotels',
                    'Breakfast',
                    'Private transfers',
                    'Budget; Travelers; Holiday seekers'
                ),
                (
                    'TP00002',
                    'Grand India Adventure Escape 0002',
                    'Enjoy a 6-day family holiday covering Leh, Nubra Valley, Pangong. This adventure tour is suitable for travelers interested in scenic drive, spa and wellness.',
                    'India',
                    'Leh, Nubra Valley, Pangong',
                    6,
                    5,
                    'Adventure',
                    'Family',
                    2697.00,
                    'USD',
                    'April to June',
                    'Leh sightseeing; Beach relaxation',
                    'scenic drive; spa and wellness',
                    'resorts',
                    'Breakfast and selected lunches',
                    'Shared coach',
                    'Family; Travelers; Holiday seekers'
                );";

            await cmd.ExecuteNonQueryAsync();
            Console.WriteLine("✓ Sample data inserted successfully");
        }
    }
}