using Portal.Options;
using Portal.Persistence.Models;
using Portal.Services;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using Portal.Tenancy;

namespace Portal.Repositories;

public class MongoOrderRepository : IOrderRepository
{
    private readonly IMongoClient _client;
    private readonly IMongoCollection<OrderModel> _orders;
    private readonly IMongoCollection<BsonDocument> _counters;
    private readonly OrganizationContext _organizationCtx;

    public MongoOrderRepository(IMongoClient client, IOptions<MongoDBOptions> options, OrganizationContext organizationCtx)
    {
        MongoDBOptions mongoDBOptions = options.Value;
        _client = client;
        _organizationCtx = organizationCtx;
        IMongoDatabase database = _client.GetDatabase(mongoDBOptions.DatabaseName);
        _orders = database.GetCollection<OrderModel>(mongoDBOptions.OrdersCollection);
        _counters = database.GetCollection<BsonDocument>(mongoDBOptions.CountersCollection);
    }

    public async Task<OrderModel> CreateAsync(Order order, CancellationToken cancellationToken)
    {
        OrganizationKey org = _organizationCtx.Key;
        var counterFilter = Builders<BsonDocument>.Filter.Eq(
            "_id", $"orders:{org.OrganizationProvider}:{org.OrganizationId}");

        // Initialize outside the transaction so concurrent first orders can share the same counter.
        try
        {
            await _counters.UpdateOneAsync(
                counterFilter,
                Builders<BsonDocument>.Update.SetOnInsert("seq", 0),
                new UpdateOptions { IsUpsert = true, Collation = Collation.Simple },
                cancellationToken);
        }
        catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
        {
            // Another invocation inserted this counter while we were initializing it.
        }

        using IClientSessionHandle session = await _client.StartSessionAsync(cancellationToken: cancellationToken);

        return await session.WithTransactionAsync(async (sess, ct) =>
        {
            var update = Builders<BsonDocument>.Update.Inc("seq", 1);
            var options = new FindOneAndUpdateOptions<BsonDocument>
            {
                ReturnDocument = ReturnDocument.After,
                Collation = Collation.Simple,
            };

            BsonDocument counter = await _counters.FindOneAndUpdateAsync(sess, counterFilter, update, options, ct);
            int orderNumber = counter["seq"].AsInt32;

            OrderModel orderModel = order.FromDomain(org, orderNumber);
            await _orders.InsertOneAsync(sess, orderModel, options: null, ct);

            return orderModel;
        }, cancellationToken: cancellationToken);
    }

    public Task<List<OrderModel>> GetAllAsync(CancellationToken cancellationToken)
    {
        var (provider, organizationId) = _organizationCtx.Key;
        return _orders
            .Find(order => order.OrganizationProvider == provider && order.OrganizationId == organizationId,
                new FindOptions { Collation = Collation.Simple })
            .ToListAsync(cancellationToken);
    }
}
