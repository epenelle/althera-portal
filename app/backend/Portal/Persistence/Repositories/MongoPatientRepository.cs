using Portal.Models;
using Portal.Options;
using Portal.Persistence.Models;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using Portal.Tenancy;

namespace Portal.Repositories;

public class MongoPatientRepository : IPatientRepository
{
    private readonly IMongoCollection<PatientModel> _patients;
    private readonly OrganizationContext _organizationCtx;
    
    public MongoPatientRepository(IMongoClient client, IOptions<MongoDBOptions> options, OrganizationContext organizationCtx)
    {
        MongoDBOptions mongoDBOptions = options.Value;
        _organizationCtx = organizationCtx;
        IMongoDatabase database = client.GetDatabase(mongoDBOptions.DatabaseName);
        _patients = database.GetCollection<PatientModel>(mongoDBOptions.PatientsCollection);
    }
    
    public async Task<PatientModel> CreateAsync(Patient patient, CancellationToken cancellationToken)
    {
        PatientModel patientModel = patient.FromDomain(_organizationCtx.Key);
        await _patients.InsertOneAsync(patientModel, options: null, cancellationToken);
        return patientModel;
    }

    public Task<List<PatientModel>> GetAll(CancellationToken cancellationToken)
    {
        return _patients
            .Find(OrganizationFilter(), new FindOptions { Collation = Collation.Simple })
            .ToListAsync(cancellationToken);
    }

    public async Task<PatientModel?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var filter = OrganizationFilter() & Builders<PatientModel>.Filter.Eq(p => p.PatientId, id);
        return await _patients
            .Find(filter, new FindOptions { Collation = Collation.Simple })
            .FirstOrDefaultAsync(cancellationToken);
    }

    private FilterDefinition<PatientModel> OrganizationFilter()
    {
        var (provider, organizationId) = _organizationCtx.Key;
        return Builders<PatientModel>.Filter.Where(p =>
            p.OrganizationProvider == provider && p.OrganizationId == organizationId);
    }
}
