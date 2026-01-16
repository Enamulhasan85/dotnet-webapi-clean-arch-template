using AspNetCore.Identity.MongoDbCore.Models;
using MongoDB.Bson;
using MongoDbGenericRepository.Attributes;

namespace Template.Domain.Identity;

[CollectionName("roles")]
public class ApplicationRole : MongoIdentityRole<ObjectId>
{
    public ApplicationRole() : base()
    {
    }
    public ApplicationRole(string roleName) : base(roleName)
    {
        Name = roleName;
    }
}
