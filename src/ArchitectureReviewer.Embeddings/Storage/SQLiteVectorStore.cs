using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace ArchitectureReviewer.Embeddings.Storage;

/// <summary>
/// SQLite-based vector storage with similarity search
/// </summary>
public sealed class SQLiteVectorStore : IDisposable
{
    private readonly ILogger<SQLiteVectorStore> _logger;
    private readonly string _connectionString;
    private SqliteConnection? _connection;

    public SQLiteVectorStore(ILogger<SQLiteVectorStore> logger, string storagePath)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        Directory.CreateDirectory(Path.GetDirectoryName(storagePath) ?? ".");
        _connectionString = $"Data Source={storagePath}";
    }

    /// <summary>
    /// Initializes the database schema
    /// </summary>
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        _connection = new SqliteConnection(_connectionString);
        await _connection.OpenAsync(cancellationToken);

        var createTableCommand = _connection.CreateCommand();
        createTableCommand.CommandText = @"
            CREATE TABLE IF NOT EXISTS Embeddings (
                Id TEXT PRIMARY KEY,
                ComponentId TEXT NOT NULL,
                ComponentName TEXT NOT NULL,
                Vector TEXT NOT NULL,
                Dimension INTEGER NOT NULL,
                Metadata TEXT,
                CreatedAt TEXT NOT NULL
            );

            CREATE INDEX IF NOT EXISTS idx_component_id ON Embeddings(ComponentId);
            CREATE INDEX IF NOT EXISTS idx_component_name ON Embeddings(ComponentName);
        ";

        await createTableCommand.ExecuteNonQueryAsync(cancellationToken);

        _logger.LogInformation("SQLite vector store initialized");
    }

    /// <summary>
    /// Stores embeddings in the database
    /// </summary>
    public async Task StoreEmbeddingsAsync(Dictionary<string, float[]> embeddings, Dictionary<string, (string componentId, string componentName)> metadata, CancellationToken cancellationToken = default)
    {
        if (_connection == null)
            throw new InvalidOperationException("Store not initialized");

        _logger.LogInformation("Storing {Count} embeddings", embeddings.Count);

        using var transaction = _connection.BeginTransaction();

        foreach (var kvp in embeddings)
        {
            var (componentId, componentName) = metadata.GetValueOrDefault(kvp.Key, (kvp.Key, kvp.Key));

            var command = _connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = @"
                INSERT OR REPLACE INTO Embeddings 
                (Id, ComponentId, ComponentName, Vector, Dimension, Metadata, CreatedAt)
                VALUES (@id, @componentId, @componentName, @vector, @dimension, @metadata, @createdAt)
            ";

            command.Parameters.AddWithValue("@id", kvp.Key);
            command.Parameters.AddWithValue("@componentId", componentId);
            command.Parameters.AddWithValue("@componentName", componentName);
            command.Parameters.AddWithValue("@vector", SerializeVector(kvp.Value));
            command.Parameters.AddWithValue("@dimension", kvp.Value.Length);
            command.Parameters.AddWithValue("@metadata", "{}");
            command.Parameters.AddWithValue("@createdAt", DateTime.UtcNow.ToString("O"));

            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);

        _logger.LogInformation("Stored {Count} embeddings successfully", embeddings.Count);
    }

    /// <summary>
    /// Loads all embeddings from the database
    /// </summary>
    public async Task<Dictionary<string, float[]>> LoadEmbeddingsAsync(CancellationToken cancellationToken = default)
    {
        if (_connection == null)
            throw new InvalidOperationException("Store not initialized");

        var embeddings = new Dictionary<string, float[]>();

        var command = _connection.CreateCommand();
        command.CommandText = "SELECT Id, Vector FROM Embeddings";

        using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            var id = reader.GetString(0);
            var vectorJson = reader.GetString(1);
            var vector = DeserializeVector(vectorJson);

            embeddings[id] = vector;
        }

        _logger.LogInformation("Loaded {Count} embeddings from storage", embeddings.Count);

        return embeddings;
    }

    /// <summary>
    /// Finds similar vectors using brute-force cosine similarity
    /// </summary>
    public async Task<List<(string id, string componentName, float similarity)>> FindSimilarAsync(
        float[] queryVector,
        int topK,
        CancellationToken cancellationToken = default)
    {
        if (_connection == null)
            throw new InvalidOperationException("Store not initialized");

        var results = new List<(string id, string componentName, float similarity)>();

        var command = _connection.CreateCommand();
        command.CommandText = "SELECT Id, ComponentName, Vector FROM Embeddings";

        using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            var id = reader.GetString(0);
            var componentName = reader.GetString(1);
            var vectorJson = reader.GetString(2);
            var vector = DeserializeVector(vectorJson);

            var similarity = ComputeCosineSimilarity(queryVector, vector);
            results.Add((id, componentName, similarity));
        }

        return results
            .OrderByDescending(r => r.similarity)
            .Take(topK)
            .ToList();
    }

    private string SerializeVector(float[] vector)
    {
        return JsonSerializer.Serialize(vector);
    }

    private float[] DeserializeVector(string json)
    {
        return JsonSerializer.Deserialize<float[]>(json) ?? Array.Empty<float>();
    }

    private float ComputeCosineSimilarity(float[] a, float[] b)
    {
        if (a.Length != b.Length)
            return 0;

        var dotProduct = 0.0f;
        var magnitudeA = 0.0f;
        var magnitudeB = 0.0f;

        for (int i = 0; i < a.Length; i++)
        {
            dotProduct += a[i] * b[i];
            magnitudeA += a[i] * a[i];
            magnitudeB += b[i] * b[i];
        }

        var magnitude = Math.Sqrt(magnitudeA) * Math.Sqrt(magnitudeB);

        return magnitude > 0 ? dotProduct / (float)magnitude : 0;
    }

    public void Dispose()
    {
        _connection?.Dispose();
    }
}