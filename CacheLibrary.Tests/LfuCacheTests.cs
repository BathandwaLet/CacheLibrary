using Xunit;
using CacheLibrary.Core;

namespace CacheLibrary.Tests;

public class LfuCacheTests
{
    
       //TryGetValue
       
       // Miss on empty cache → false
       [Fact]
       public void TryGetValue_GetValueThatDoesNotExist_ReturnsFalse()
       {
              //arrange
              var cache = new LfuCache<string, int>(2);
              
              //act
              bool isFound = cache.TryGetValue("testkey", out int value);

              //assert
              Assert.False(isFound);
       }
       // Hit on existing key → true, correct value
       [Fact]
       public void TryGetValue_GetValueThatExists_ReturnsTrue()
       {
              //arrange
              var cache = new LfuCache<string, int>(2);
              cache.TrySetValue("testkey", 1);
              
              //act
              bool isFound = cache.TryGetValue("testkey", out int value);
              
              //assert
              Assert.True(isFound);
              Assert.Equal(1, value);
       }
       
       // Hit increments count and moves node to a new bucket
       // (verify indirectly — e.g. access key A twice, key B once, force eviction, confirm B was evicted not A)
       [Fact]
       public void TryGetValue_CacheHitIncrementsAndMovesToHead_AddAnotherNode_EvictsLfuNode()
       {
              //arrange
              var cache = new LfuCache<string, int>(2);
              cache.TrySetValue("testkey", 1);
              cache.TrySetValue("testkey1", 2);
              
              //act
              int value;
              cache.TryGetValue("testkey", out value);
              cache.TryGetValue("testkey", out value);
              cache.TryGetValue("testkey1", out int value1);
              
              cache.TrySetValue("testkey2", 3);

              bool isEvicted = !cache.TryGetValue("testkey1", out value1);
              bool teskeyStillPresent = cache.TryGetValue("testkey", out value);
              
              //assert
              Assert.True(isEvicted);
              Assert.True(teskeyStillPresent);
              Assert.Equal(1, value);
       }
       
       // Hit on a key that's the only item in its bucket → bucket empties and gets removed correctly, no crash on subsequent operations
       [Fact]
       public void TryGetValue_CacheHitOnTheOnlyItemInBucket()
       {
              //arrange
              var cache = new LfuCache<string, int>(2);
              cache.TrySetValue("key_1", 1);
              cache.TrySetValue("key_2", 2);
              
              //act
              cache.TryGetValue("key_1", out int value1);
              cache.TryGetValue("key_1", out value1);
              cache.TrySetValue("key_3", 3);
              
              bool key_1Present = cache.TryGetValue("key_1", out value1);
              bool key_2Present = cache.TryGetValue("key_2", out int value2);
              bool key_3Present = cache.TryGetValue("key_3", out int value3);
              
              //assert
              Assert.True(key_1Present);
              Assert.Equal(1, value1);
              
              Assert.False(key_2Present);
              
              Assert.True(key_3Present);
              Assert.Equal(3, value3);
       }
       
       //TrySetValue
       
       // New key, cache under capacity → retrievable afterward, starts at frequency 1
       [Fact]
       public void TrySetValue_InsertANewKeyInCacheUnderCapacity_AndIsRetrievable_ReturnsTrue()
       {
              //arrange
              var cache = new LfuCache<string, int>(2);
              cache.TrySetValue("key_1", 1);

              //act
              bool insertedNewKey, isRetrievable;

              insertedNewKey = cache.TrySetValue("key_2", 2);
              isRetrievable = cache.TryGetValue("key_2", out int value2);

              //assert
              Assert.True(insertedNewKey);
              Assert.True(isRetrievable);
              Assert.Equal(2, value2);

       }
       
       // Existing key → value updates
       [Fact]
       public void TrySetValue_UpdateAnExistingKey_ReturnsTrue()
       {
              //arrange
              var cache = new LfuCache<string, int>(3);
              cache.TrySetValue("key_1", 0);
              
              //act
              bool isUpdated = cache.TrySetValue("key_1", 1);
              cache.TryGetValue("key_1", out int value);
              
              //assert
              Assert.True(isUpdated);
              Assert.Equal(1, value);
       }
       
       // New key, cache at capacity → evicts the correct LFU node (lowest count)
       [Fact]
       public void TrySetValue_InsertANewKeyInCacheAtCapacityEvictsTheCorrectLfuNode_ReturnsTrue()
       {
              //arrange
              var cache = new LfuCache<string, int>(4);
              cache.TrySetValue("key_1", 1);
              cache.TrySetValue("key_2", 2);
              cache.TrySetValue("key_3", 3);
              cache.TrySetValue("key_4", 4);

              cache.TryGetValue("key_1", out int value1);
              
              cache.TryGetValue("key_2", out int value2);
              cache.TryGetValue("key_2", out value2);
              
              cache.TryGetValue("key_3", out int value3);
              cache.TryGetValue("key_3", out value3);
              cache.TryGetValue("key_3", out value3);
              
              cache.TryGetValue("key_4", out int value4);
              cache.TryGetValue("key_4", out value4);
              cache.TryGetValue("key_4", out value4);
              cache.TryGetValue("key_4", out value4);
              cache.TryGetValue("key_4", out value4);
              
              // #1| key 1| #2 | key 2 | #3 | key 3 | #4 | key 4 | key should be evicted
              
              //act
              bool isInserted = cache.TrySetValue("key_5", 5);
              bool isEvictedFromCache = cache.TryGetValue("key_1", out value1);
              bool isInCache = cache.TryGetValue("key_5", out int value5);

              //assert
              Assert.True(isInserted);
              Assert.True(isInCache);
              Assert.False(isEvictedFromCache);
              
       }
       
       // Tie-break: two keys with equal count, cache at capacity, insert new key → the least-recently-used of the tied
       // pair gets evicted (proves LRU-within-bucket tie-break works)
       [Fact]
       public void TrySetValue_InsertingANewKeyInATiedCacheEvictsTheLruFromTheCache_ReturnsTrue()
       {
              //arrange
              var cache = new LfuCache<string, int>(2);
              cache.TrySetValue("key_1", 1);
              cache.TrySetValue("key_2", 2);

              cache.TryGetValue("key_1", out int value1);
              cache.TryGetValue("key_1", out value1);
              cache.TryGetValue("key_1", out value1);
              
              cache.TryGetValue("key_2", out int value2);
              cache.TryGetValue("key_2", out value2);
              cache.TryGetValue("key_2", out value2);
              
              //act
              bool isInserted = cache.TrySetValue("key_3", 3);
              bool isRemoved = cache.TryGetValue("key_1", out value1);

              //assert
              Assert.False(isRemoved);
              Assert.True(isInserted);

       }
       
       // _minFrequency correctly resets to 1 after inserting a new key into a cache where all existing items have higher counts
       
       //TryRemoveValue
       
       // Remove missing key → false
       [Fact]
       public void TryRemoveValue_RemoveMissingKey_ReturnsFalse()
       {
              //arrange
              var cache = new LfuCache<string, int>(2);
              cache.TrySetValue("key_1", 1);
              
              //act
              var isRemoved = cache.TryRemoveValue("key_2");

              //assert
              Assert.False(isRemoved);
       }
       // Remove existing key that's the sole item in its bucket → true, _minFrequency recalculates correctly if it was the min bucket
       // Remove existing key that's not alone in its bucket → true, bucket survives with remaining items intact
       [Fact]
       public void TryRemoveValue_RemoveExistingKeyFromABucketWithAAnotherNodePresent_ReturnsTrue()
       {
              //arrange
              var cache = new LfuCache<string, int>(3);
              cache.TrySetValue("key_1", 1);
              cache.TrySetValue("key_2", 2);
              cache.TrySetValue("key_3", 3);
              
              //act
              cache.TryGetValue("key_1", out int value1);
              cache.TryGetValue("key_1", out value1);
              cache.TryGetValue("key_1", out value1);
              
              cache.TryGetValue("key_2", out int value2);
              cache.TryGetValue("key_2", out value2);
              cache.TryGetValue("key_2", out value2);

              bool key_1_isRemoved = cache.TryRemoveValue("key_1");
              bool key_2_stillPresent = cache.TryGetValue("key_2", out value2);

              //assert
              Assert.True(key_1_isRemoved);
              Assert.True(key_2_stillPresent);

       }
       
}