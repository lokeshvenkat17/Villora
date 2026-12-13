using Villora.Modules.Geography.Import;
using Villora.Tests.Fixtures;

namespace Villora.UnitTests.Geography;

/// <summary>Parsing and cross-validation of the six exports. No database involved.</summary>
public class LgdSnapshotBuilderTests
{
    private static LgdSnapshot Build(SyntheticLgd lgd) => LgdSnapshotBuilder.Build(lgd.Write(), SyntheticLgd.StateCode);

    private static IEnumerable<string> IssueCodes(LgdSnapshot s) => s.Issues.Select(i => $"{i.Role}:{i.Code}");

    [Fact]
    public void Clean_fixture_builds_without_issues_and_keeps_every_relationship()
    {
        using var lgd = new SyntheticLgd();
        var s = Build(lgd);

        Assert.Empty(s.Issues);
        Assert.Equal("IN-28", s.Scope);
        Assert.Equal("Test State", s.State.NameEn);
        Assert.Equal("S", s.State.StateOrUt);
        Assert.Equal(2, s.Districts.Count);
        Assert.Equal(3, s.SubDistricts.Count);
        Assert.Equal(5, s.Villages.Count);
        Assert.Equal(5, s.LocalBodies.Count);
        // Village 700002 has two GPs; 700004 has only a blank row.
        Assert.Equal(5, s.Coverage.Count);
        Assert.Equal(2, s.Coverage.Count(c => c.VillageCode == "700002"));
        Assert.Equal(1, s.VillagesWithoutLocalBody);
        Assert.DoesNotContain(s.Coverage, c => c.VillageCode == "700004");
        Assert.Equal(6, s.Sources.Count);
    }

    [Fact]
    public void Codes_stay_text_and_leading_zero_census_codes_are_preserved()
    {
        using var lgd = new SyntheticLgd();
        var s = Build(lgd);

        Assert.Equal("08001", s.SubDistricts.Single(x => x.Code == "8001").Census2011);
        Assert.Equal("000000", s.Villages.Single(x => x.Code == "700003").Census2011);
        Assert.Equal("28", s.State.Census2011);
    }

    [Fact]
    public void Local_names_are_kept_exactly_and_empty_becomes_null()
    {
        using var lgd = new SyntheticLgd();
        var s = Build(lgd);

        Assert.Equal("టెస్ట్‌పాడు", s.Villages.Single(x => x.Code == "700001").NameLocal);
        Assert.Null(s.Villages.Single(x => x.Code == "700002").NameLocal);
        Assert.Equal("Test GP Two", s.LocalBodies.Single(x => x.Code == "500002").NameLocal);
    }

    [Fact]
    public void Fingerprint_is_stable_for_identical_files_and_changes_with_content()
    {
        using var a = new SyntheticLgd();
        using var b = new SyntheticLgd();
        var first = Build(a).Fingerprint;
        Assert.Equal(first, Build(b).Fingerprint);

        b.Villages[0][7] = "Renamed Testpadu";
        Assert.NotEqual(first, Build(b).Fingerprint);
    }

    [Fact]
    public async Task Fixtures_written_at_different_times_are_byte_identical()
    {
        using var a = new SyntheticLgd();
        var first = Build(a).Fingerprint;
        await Task.Delay(2100, TestContext.Current.CancellationToken); // past the zip format's 2-second time resolution
        using var b = new SyntheticLgd();
        Assert.Equal(first, Build(b).Fingerprint);
    }

    [Fact]
    public void Missing_parent_mandal_is_blocking()
    {
        using var lgd = new SyntheticLgd();
        lgd.Villages[0][3] = "8999";
        Assert.Contains("village:missing_parent_subdistrict", IssueCodes(Build(lgd)));
    }

    [Fact]
    public void Village_district_that_disagrees_with_its_mandal_is_blocking()
    {
        using var lgd = new SyntheticLgd();
        lgd.Villages[0][1] = "9002";
        Assert.Contains("village:ancestor_mismatch", IssueCodes(Build(lgd)));
    }

    [Fact]
    public void Duplicate_codes_within_a_type_are_blocking()
    {
        using var lgd = new SyntheticLgd();
        lgd.Villages[1][5] = "700001";
        Assert.Contains("village:duplicate_code", IssueCodes(Build(lgd)));
    }

    [Fact]
    public void Same_code_in_different_entity_types_is_allowed()
    {
        // Mandal Panchayat 8001 shares its code with mandal 8001, as 297 real AP bodies do.
        using var lgd = new SyntheticLgd();
        var s = Build(lgd);
        Assert.Contains(s.SubDistricts, x => x.Code == "8001");
        Assert.Contains(s.LocalBodies, x => x.Code == "8001");
        Assert.Empty(s.Issues);
    }

    [Fact]
    public void Same_village_name_in_one_mandal_is_not_an_issue()
    {
        using var lgd = new SyntheticLgd();
        var s = Build(lgd);
        Assert.Equal(2, s.Villages.Count(v => v.NameEn == "Testpadu" && v.SubDistrictCode == "8001"));
        Assert.Empty(s.Issues);
    }

    [Theory]
    [InlineData("7000x1")]
    [InlineData("0700001")]
    [InlineData("700001.0")]
    public void Non_canonical_codes_are_blocking(string code)
    {
        using var lgd = new SyntheticLgd();
        lgd.Villages[0][5] = code;
        Assert.Contains("village:non_canonical_code", IssueCodes(Build(lgd)));
    }

    [Fact]
    public void Gram_panchayat_with_wrong_tier_parent_is_blocking()
    {
        using var lgd = new SyntheticLgd();
        lgd.LocalBodies[2][7] = "600001"; // GP pointing straight at the Zilla Parishad
        Assert.Contains("local_body:parent_wrong_tier", IssueCodes(Build(lgd)));
    }

    [Fact]
    public void Local_body_parent_missing_from_export_is_blocking()
    {
        using var lgd = new SyntheticLgd();
        lgd.LocalBodies[2][7] = "8999";
        Assert.Contains("local_body:parent_not_in_export", IssueCodes(Build(lgd)));
    }

    [Fact]
    public void Mapping_to_a_body_that_is_not_a_gram_panchayat_is_blocking()
    {
        using var lgd = new SyntheticLgd();
        lgd.Mapping[0] = ("700001", "8001"); // the Mandal Panchayat
        Assert.Contains("village_gp_mapping:local_body_not_gram_panchayat", IssueCodes(Build(lgd)));
    }

    [Fact]
    public void Mapping_to_an_unknown_body_or_village_is_blocking()
    {
        using var lgd = new SyntheticLgd();
        lgd.Mapping[0] = ("700001", "509999");
        lgd.Mapping.Add(("799999", "500001"));
        var codes = IssueCodes(Build(lgd)).ToList();
        Assert.Contains("village_gp_mapping:local_body_not_in_pri_export", codes);
        Assert.Contains("village_gp_mapping:village_not_in_village_export", codes);
    }

    [Fact]
    public void Duplicate_mapping_rows_are_blocking()
    {
        using var lgd = new SyntheticLgd();
        lgd.Mapping.Add(("700001", "500001"));
        Assert.Contains("village_gp_mapping:duplicate_mapping", IssueCodes(Build(lgd)));
    }

    [Fact]
    public void A_village_missing_from_the_mapping_export_is_blocking_but_a_blank_row_is_not()
    {
        using var lgd = new SyntheticLgd();
        lgd.Mapping.RemoveAll(m => m.Village == "700005");
        var s = Build(lgd);
        Assert.Contains("village_gp_mapping:village_absent_from_mapping", IssueCodes(s));
        Assert.DoesNotContain(s.Issues, i => i.Detail == "700004");
    }

    [Fact]
    public void Requested_state_must_exist_exactly_once()
    {
        using var lgd = new SyntheticLgd();
        lgd.States.RemoveAt(0);
        Assert.Contains("state:state_not_unique", IssueCodes(Build(lgd)));
    }

    [Fact]
    public void A_report_for_a_different_state_is_rejected_by_title()
    {
        using var lgd = new SyntheticLgd();
        var files = lgd.Write();
        Assert.Throws<LgdFormatException>(() => LgdSnapshotBuilder.Build(files, "36"));
    }

    [Fact]
    public void A_changed_header_fails_closed()
    {
        using var lgd = new SyntheticLgd();
        var files = lgd.Write();
        File.WriteAllText(files.Villages, File.ReadAllText(files.Villages).Replace("Village Status", "Status", StringComparison.Ordinal));
        Assert.Throws<LgdFormatException>(() => LgdSnapshotBuilder.Build(files, SyntheticLgd.StateCode));
    }

    [Fact]
    public void A_doctype_in_the_xml_is_refused()
    {
        using var lgd = new SyntheticLgd();
        var files = lgd.Write();
        var text = File.ReadAllText(files.Districts);
        File.WriteAllText(files.Districts, text.Replace("<Workbook", "<!DOCTYPE x [<!ENTITY e \"boom\">]><Workbook", StringComparison.Ordinal));
        Assert.Throws<System.Xml.XmlException>(() => LgdSnapshotBuilder.Build(files, SyntheticLgd.StateCode));
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("  ", null)]
    [InlineData("Testpadu", "latin")]
    [InlineData("టెస్ట్‌పాడు", "telugu")]
    [InlineData("టెస్ట్ (U)", "latin+telugu")]
    [InlineData("123", "no-letters")]
    public void Script_detection_reports_glyphs_not_language(string? text, string? expected) =>
        Assert.Equal(expected, ScriptDetector.Detect(text));
}
