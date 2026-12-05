namespace DolApp.Core.Errors;

public static class ErrorCodes
{
    // Genel: middleware metodu kullanılır
    public const string InvalidRequest = "invalid_request";
    public const string InternalError = "internal_error";
    public const string Unauthorized = "unauthorized";
    public const string InvalidId = "invalid_id";
    public const string NotFound = "not_found";


    // Hesap oluşumu için gerekli olan hata kodları
    public const string EmailTaken = "email_taken";
    public const string InvalidCredentials = "invalid_credentials";
    public const string WeakPassword = "weak_password";
    public const string RequiredFields = "required_fields";
    public const string InvalidEmail = "invalid_email";
    public const string Under18 = "under_18";
    public const string ConsentRequired = "consent_required";
    public const string SamePassword = "same_password";
    public const string AccountDeletionFailed = "account_deletion_failed";

    // Şehrim
    public const string CityRequired = "city_required";
    public const string DistrictNotInCity = "district_not_in_city";

    // Konum
    public const string LocationOutOfRange = "location_out_of_range";

    // Hava durumu
    public const string DateOutOfRange = "date_out_of_range";
    public const string TimePassed = "time_passed";
    public const string WeatherUnavailable = "weather_unavailable";
    public const string UnsupportedFile = "unsupported_file";
    public const string FileTooLarge = "file_too_large";
    public const string ImageUnreadable = "image_unreadable";
    public const string AnalysisFailed = "analysis_failed";
    public const string NotADraft = "not_a_draft";


    // Karşılaştırma (C5, C6)
    public const string RecommendationFailed = "recommendation_failed";
    public const string WardrobeNotReady = "wardrobe_not_ready";
    public const string NoCandidates = "no_candidates";
    public const string AlreadyAnswered = "already_answered";
    public const string NotSelected = "not_selected";


    // Ekip ucu: dışa aktarma (C10)
    public const string Forbidden = "forbidden";

}