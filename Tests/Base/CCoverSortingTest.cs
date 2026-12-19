using System;
using NUnit.Framework;
using Vocaluxe.Base;
using VocaluxeLib;

namespace Tests.Base
{
    [TestFixture]
    public class CCoverSortingTest
    {
        [Test]
        public void SongSortingToType_HandlesAllESongSortingValues()
        {
            foreach (ESongSorting sorting in Enum.GetValues(typeof(ESongSorting)))
            {
                Assert.DoesNotThrow(() =>
                {
                    var type = CCover._SongSortingToType(sorting);
                    Assert.That(Enum.IsDefined(typeof(ECoverGeneratorType), type), Is.True,
                        $"Sorting '{sorting}' mapped to undefined ECoverGeneratorType '{type}'.");
                }, $"CCover._SongSortingToType threw for '{sorting}'.");
            }
        }
    }
}
