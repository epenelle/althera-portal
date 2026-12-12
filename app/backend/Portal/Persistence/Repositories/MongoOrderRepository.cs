using Portal.Options;
using Portal.Persistence.Models;
using Portal.Services;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Portal.Repositories;

public class MongoOrderRepository : IOrderRepository
{
    private readonly MongoClient _client;
    private readonly IMongoCollection<OrderModel> _orders;
    private readonly IMongoCollection<BsonDocument> _counters;

    public MongoOrderRepository(IOptions<MongoDBOptions> options)
    {
        MongoDBOptions mongoDBOptions = options.Value;
        _client = new MongoClient(mongoDBOptions.ConnectionString);
        IMongoDatabase database = _client.GetDatabase(mongoDBOptions.DatabaseName);
        _orders = database.GetCollection<OrderModel>(mongoDBOptions.OrdersCollection);
        _counters = database.GetCollection<BsonDocument>(mongoDBOptions.CountersCollection);
    }

    public async Task<OrderModel> CreateAsync(Order order, CancellationToken cancellationToken)
    {
        using IClientSessionHandle session = await _client.StartSessionAsync(cancellationToken: cancellationToken);

        return await session.WithTransactionAsync(async (sess, ct) =>
        {
            var filter = Builders<BsonDocument>.Filter.Eq("_id", "orders");
            var update = Builders<BsonDocument>.Update.Inc("seq", 1);
            var opts = new FindOneAndUpdateOptions<BsonDocument> { ReturnDocument = ReturnDocument.After, IsUpsert = true };

            BsonDocument counter = await _counters.FindOneAndUpdateAsync(sess, filter, update, opts, ct);
            int orderNumber = counter["seq"].AsInt32;

            OrderModel orderModel = order.FromDomain(orderNumber);
            await _orders.InsertOneAsync(sess, orderModel, options: null, ct);

            return orderModel;
        }, cancellationToken: cancellationToken);
    }

    public async Task<List<OrderModel>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await (await _orders.FindAsync(_ => true, null, cancellationToken)).ToListAsync(cancellationToken);
    }
}