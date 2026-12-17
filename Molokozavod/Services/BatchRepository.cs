using Molokozavod.Models;
using Npgsql;
using NpgsqlTypes;

namespace Molokozavod.Services;

public sealed class BatchRepository
{
    private readonly DatabaseService _database;
    public BatchRepository(DatabaseService database) => _database = database;

    public async Task<IReadOnlyList<Product>> GetProductsAsync()
    {
        await using var c = await _database.OpenAsync();
        await using var cmd = new NpgsqlCommand("select product_id, product_name, shelf_life_hours, is_raw_material, stock_quantity from products order by product_id", c);
        await using var r = await cmd.ExecuteReaderAsync();
        var result = new List<Product>();
        while (await r.ReadAsync()) result.Add(new Product(r.GetInt32(0), r.GetString(1), r.GetInt32(2), r.GetBoolean(3), r.GetDecimal(4)));
        return result;
    }

    public async Task<IReadOnlyList<Status>> GetStatusesAsync()
    {
        await using var c = await _database.OpenAsync();
        await using var cmd = new NpgsqlCommand("select status_id, status_name from statuses order by status_id", c);
        await using var r = await cmd.ExecuteReaderAsync();
        var result = new List<Status>();
        while (await r.ReadAsync()) result.Add(new Status(r.GetInt32(0), r.GetString(1)));
        return result;
    }

    public async Task<IReadOnlyList<Batch>> GetBatchesAsync()
    {
        await using var c = await _database.OpenAsync();
        const string sql = "select b.batch_id, b.product_id, p.product_name, b.status_id, s.status_name, b.production_datetime, b.raw_quantity, b.volume, p.shelf_life_hours from batches b join products p on p.product_id=b.product_id join statuses s on s.status_id=b.status_id order by b.production_datetime";
        await using var cmd = new NpgsqlCommand(sql, c);
        await using var r = await cmd.ExecuteReaderAsync();
        var result = new List<Batch>();
        while (await r.ReadAsync()) result.Add(new Batch(r.GetInt32(0), r.GetInt32(1), r.GetString(2), r.GetInt32(3), r.GetString(4), r.GetDateTime(5), r.GetDecimal(6), r.GetDecimal(7), r.GetInt32(8)));
        return result;
    }

    public async Task<IReadOnlyList<RawOption>> GetRawOptionsAsync(int productId)
    {
        await using var c = await _database.OpenAsync();
        const string sql = "select b.batch_id, p.product_name, greatest(b.volume - coalesce((select sum(x.raw_quantity) from batches x where x.raw_batch_id=b.batch_id),0),0) available_quantity, s.status_name from batches b join products p on p.product_id=b.product_id join statuses s on s.status_id=b.status_id where b.status_id in (select status_id from statuses where status_name in ('Произведено','Переработано')) and b.volume > coalesce((select sum(x.raw_quantity) from batches x where x.raw_batch_id=b.batch_id),0) order by b.production_datetime";
        await using var cmd = new NpgsqlCommand(sql, c);
        await using var r = await cmd.ExecuteReaderAsync();
        var result = new List<RawOption>();
        while (await r.ReadAsync()) result.Add(new RawOption(r.GetInt32(0), r.GetString(1), r.GetDecimal(2), r.GetString(3)));
        return result;
    }

    public async Task AddBatchAsync(BatchCreateRequest request)
    {
        await using var c = await _database.OpenAsync();
        await using var tx = await c.BeginTransactionAsync();
        const string sql = "select create_batch(@product_id,@raw_batch_id,@raw_quantity)";
        await using var cmd = new NpgsqlCommand(sql, c, tx);
        cmd.Parameters.AddWithValue("product_id", request.ProductId);
        cmd.Parameters.AddWithValue("raw_batch_id", request.RawBatchId);
        cmd.Parameters.AddWithValue("raw_quantity", NpgsqlDbType.Numeric, request.RawQuantity);
        await cmd.ExecuteScalarAsync();
        await tx.CommitAsync();
    }

    public async Task ChangeStatusAsync(int batchId, string statusName)
    {
        await using var c = await _database.OpenAsync();
        await using var cmd = new NpgsqlCommand("update batches set status_id=(select status_id from statuses where status_name=@status) where batch_id=@id", c);
        cmd.Parameters.AddWithValue("status", statusName);
        cmd.Parameters.AddWithValue("id", batchId);
        await cmd.ExecuteNonQueryAsync();
    }
}
