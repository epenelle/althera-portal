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
    private readonly OrganizationContext _clinic;
    
    public MongoPatientRepository(IMongoClient client, IOptions<MongoDBOptions> options, OrganizationContext clinic)
    {
        MongoDBOptions mongoDBOptions = options.Value;
        _clinic = clinic;
        IMongoDatabase database = client.GetDatabase(mongoDBOptions.DatabaseName);
        _patients = database.GetCollection<PatientModel>(mongoDBOptions.PatientsCollection);
    }
    
    public async Task<PatientModel> CreateAsync(Patient patient, CancellationToken cancellationToken)
    {
        PatientModel patientModel = patient.FromDomain(_clinic.Key);
        await _patients.InsertOneAsync(patientModel, options: null, cancellationToken);
        return patientModel;
    }

    public Task<List<PatientModel>> GetAll(CancellationToken cancellationToken)
    {
        return _patients
            .Find(ClinicFilter(), new FindOptions { Collation = Collation.Simple })
            .ToListAsync(cancellationToken);
    }

    public async Task<PatientModel?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var filter = ClinicFilter() & Builders<PatientModel>.Filter.Eq(p => p.PatientId, id);
        return await _patients
            .Find(filter, new FindOptions { Collation = Collation.Simple })
            .FirstOrDefaultAsync(cancellationToken);
    }

    private FilterDefinition<PatientModel> ClinicFilter()
    {
        var (provider, organizationId) = _clinic.Key;
        return Builders<PatientModel>.Filter.Where(p =>
            p.OrganizationProvider == provider && p.OrganizationId == organizationId);
    }
}
