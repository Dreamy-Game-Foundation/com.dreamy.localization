using System;
using System.Collections.Generic;
using Dreamy.Localization.Editor.Json;
using NUnit.Framework;
namespace Dreamy.Localization.Tests
{
    public sealed class LocalizationJsonTests
    {
        [TestCase("{}")]
        [TestCase("[]")]
        [TestCase("{\"title\":null}")]
        [TestCase("{\"title\":5}")]
        [TestCase("{\"title\":\"\"}")]
        [TestCase("{\"title\":\"A\",\"title\":\"B\"}")]
        [TestCase("{\"title\":\"A\"} {}")]
        public void InvalidJsonIsRejected(string json) => Assert.Catch(() => LocalizationJson.Parse(json));
        [Test]
        public void UnicodeAndMultilineArePreserved()
        {
            var result = LocalizationJson.Parse("{\"settings.title\":\"Cài đặt\\nNgôn ngữ\"}");
            Assert.That(result["settings.title"], Is.EqualTo("Cài đặt\nNgôn ngữ"));
        }
        [Test]
        public void KeyCoverageIsOrdinalAndExact()
        {
            Assert.Throws<FormatException>(() => LocalizationJson.Validate(LocalizationJson.Parse("{\"title\":\"Title\"}"),
                LocalizationJson.Parse("{\"Title\":\"Tiêu đề\"}"), new HashSet<string>()));
        }
        [Test]
        public void MissingNumericPlaceholderIsRejected()
        {
            Assert.Throws<FormatException>(() => LocalizationJson.Validate(LocalizationJson.Parse("{\"reward\":\"Coins: {0}\"}"),
                LocalizationJson.Parse("{\"reward\":\"Xu\"}"), new HashSet<string>{"reward"}));
        }
        [Test]
        public void NestedPluralAndEscapedBracesAreValid()
        {
            LocalizationJson.Validate(LocalizationJson.Parse("{\"reward\":\"{amount:plural:one coin|{} coins}\"}"),
                LocalizationJson.Parse("{\"reward\":\"{amount:plural:một xu|{} xu}\"}"), new HashSet<string>{"reward"});
        }
    }
}
