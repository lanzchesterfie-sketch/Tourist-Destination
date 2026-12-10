using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Tourist___Destination
{
    public static class MongoHelper
    {
        private const string ConnectionUri = "mongodb://localhost:27017";
        private const string DatabaseName = "TouristRatingsDB";
        private const string CollectionName = "Ratings";

        private static IMongoCollection<RatingDocument> GetCollection()
        {
            var client = new MongoClient(ConnectionUri);
            return client.GetDatabase(DatabaseName).GetCollection<RatingDocument>(CollectionName);
        }

        public static List<RatingRow> GetRatings()
        {
            var docs = GetCollection().Find(_ => true).ToList();
            return docs.Select(d => new RatingRow(
                d.Id ?? "",
                d.Visitor,
                d.Destination,
                d.Rating,
                d.Comment,
                d.VisitDate.ToLocalTime()
            )).ToList();
        }

        public static void UpdateComment(string id, string newComment)
        {
            var filter = Builders<RatingDocument>.Filter.Eq(r => r.Id, id);
            var update = Builders<RatingDocument>.Update.Set(r => r.Comment, newComment);
            GetCollection().UpdateOne(filter, update);
        }

        public static void DeleteRating(string id)
        {
            var filter = Builders<RatingDocument>.Filter.Eq(r => r.Id, id);
            GetCollection().DeleteOne(filter);
        }

        private class RatingDocument
        {
            [BsonId]
            [BsonRepresentation(BsonType.ObjectId)]
            public string? Id { get; set; }
            public string Visitor { get; set; } = "";
            public string Destination { get; set; } = "";
            public int Rating { get; set; }
            public string Comment { get; set; } = "";
            public DateTime VisitDate { get; set; }
        }
    }
}