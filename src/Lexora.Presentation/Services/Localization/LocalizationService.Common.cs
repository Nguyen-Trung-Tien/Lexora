namespace Lexora.Presentation.Services;

public partial class LocalizationService
{
    private static void RegisterCommon(Dictionary<string, string> vi, Dictionary<string, string> en)
    {
        // ==========================================
        // Common — vi-VN (Tiếng Việt)
        // ==========================================
        // App & Shell Navigation
        vi["AppTitle"] = "Lexora - Quản lý Học Tiếng Anh";
        // Common Actions
        vi["Action_Edit"] = "Chỉnh sửa";
        vi["Action_Delete"] = "Xóa";
        vi["Action_Save"] = "Lưu";
        vi["Action_Cancel"] = "Hủy";
        vi["Action_Close"] = "Đóng";
        vi["Action_Reset"] = "Đặt lại";
        vi["Action_Filter"] = "Bộ lọc";
        vi["Action_Copy"] = "Sao chép";
        vi["Action_Copied"] = "Đã sao chép!";
        vi["Action_Select"] = "Chọn";
        vi["Action_SelectMultiple"] = "Chọn nhiều";
        vi["Action_SelectAll"] = "Chọn tất cả";
        vi["Action_DeselectAll"] = "Bỏ chọn";
        vi["Action_DeleteSelected"] = "Xóa đã chọn ({0})";
        vi["Action_CancelSelection"] = "Hủy chọn";
        vi["Action_Refresh"] = "Làm mới";
        vi["Action_Export"] = "Xuất tệp";
        vi["Action_Import"] = "Nhập tệp";
        vi["Action_Back"] = "Quay lại";
        // Toast Notifications
        vi["Toast_SuccessTitle"] = "Thành công";
        vi["Toast_ErrorTitle"] = "Đã xảy ra lỗi";
        vi["Toast_WarningTitle"] = "Cảnh báo";
        vi["Toast_InfoTitle"] = "Thông báo";
        vi["Toast_Close"] = "Đóng thông báo";
        vi["Status_Mastered"] = "Đã thành thạo";
        vi["Status_Remembered"] = "Đã nhớ";
        vi["Status_Learning"] = "Đang học";
        vi["Status_ReviewDue"] = "Cần ôn tập";
        vi["Status_NotRemembered"] = "Chưa nhớ";
        vi["Status_New"] = "Từ mới";
        vi["Exam_Name_Toeic"] = "Luyện thi TOEIC";
        vi["Exam_Name_Vstep"] = "Luyện thi VSTEP B1-C1";
        vi["Exam_Name_Ielts"] = "Luyện thi IELTS Academic";
        vi["Exam_Name_General"] = "Từ vựng chung";
        vi["Exam_Target_Toeic"] = "Mục tiêu điểm 600 - 850+";
        vi["Exam_Target_Vstep"] = "Mục tiêu bậc B1 - C1";
        vi["Exam_Target_Ielts"] = "Mục tiêu band 6.5 - 8.0+";
        vi["Exam_Target_General"] = "Làm chủ tiếng Anh hàng ngày";
        vi["Action_NotRemembered"] = "Chưa nhớ (Again)";
        vi["Action_Remembered"] = "Đã nhớ (Good)";
        // Statuses
        // Calendar Days
        vi["Day_Today"] = "Hôm nay";
        vi["Day_Tomorrow"] = "Ngày mai";
        vi["Day_Mon"] = "T2";
        vi["Day_Tue"] = "T3";
        vi["Day_Wed"] = "T4";
        vi["Day_Thu"] = "T5";
        vi["Day_Fri"] = "T6";
        vi["Day_Sat"] = "T7";
        vi["Day_Sun"] = "CN";
        vi["Export_OpenFile"] = "Mở file";
        vi["Export_OpenFolder"] = "Mở thư mục";
        vi["Progress_SummaryFormatWithUpdated"] = "Đã nhập mới: {0} | Đã cập nhật: {1} | Bỏ qua: {2} | Lỗi: {3}";
        // Newly Added Common Actions
        vi["Action_View"] = "Xem";
        vi["Action_Review"] = "Ôn tập";
        vi["Action_Quiz"] = "Thi thử";
        vi["Action_More"] = "Thêm";
        // Newly Added Splash Screen
        vi["Splash_StepReady"] = "Sẵn sàng";
        vi["Splash_Tagline"] = "HỌC TỪ VỰNG THÔNG MINH & LẶP LẠI NGẮT QUÃNG";
        vi["Splash_Initializing"] = "Đang khởi tạo...";
        vi["Splash_StatusErrorFormat"] = "Lỗi khởi tạo: {0}";
        vi["Splash_StepVersionCheck"] = "Kiểm tra phiên bản";
        vi["Splash_StepSqliteWal"] = "Khởi chạy SQLite WAL";
        vi["Splash_StepFsrsEngine"] = "Nạp FSRS Engine";
        // Newly Added Time & Relative Formatting
        vi["Time_JustNow"] = "Vừa xong";
        vi["Time_MinutesAgoFormat"] = "{0} phút trước";
        vi["Time_HoursAgoFormat"] = "{0} giờ trước";
        vi["Time_Yesterday"] = "Hôm qua";
        vi["Time_DaysAgoFormat"] = "{0} ngày trước";
        vi["Time_DaysShortFormat"] = "{0} ngày";
        vi["Time_LessThanOneDay"] = "< 1 ngày";
        // Operation Progress & Loading
        vi["Progress_ImportingTitle"] = "Đang nhập dữ liệu từ vựng";
        vi["Progress_ExportingTitle"] = "Đang xuất dữ liệu từ vựng";
        vi["Progress_BackupTitle"] = "Đang tạo bản sao lưu cơ sở dữ liệu";
        vi["Progress_RestoreTitle"] = "Đang khôi phục dữ liệu";
        vi["Progress_GeneratingTestTitle"] = "Đang khởi tạo bài kiểm tra";
        vi["Progress_CompletedTitle"] = "Hoàn tất thành công!";
        vi["Progress_DefaultPreparing"] = "Đang chuẩn bị dữ liệu...";
        vi["Progress_CompletedSummary"] = "Toàn bộ dữ liệu đã được xử lý an toàn.";
        vi["Progress_StatImported"] = "Đã nhập";
        vi["Progress_StatSkipped"] = "Bỏ qua";
        vi["Progress_StatError"] = "Lỗi";
        vi["Common_Warning"] = "Cảnh báo";
        vi["Common_Error"] = "Lỗi";
        vi["Common_Success"] = "Thành công";
        vi["Progress_SummaryFormat"] = "Đã nhập: {0} • Bỏ qua: {1} • Lỗi: {2}";
        vi["Progress_ReadingFile"] = "Đang đọc và phân tích tệp tin...";
        vi["Progress_PreparingExport"] = "Đang trích xuất dữ liệu từ vựng...";
        vi["Progress_BackupFlushing"] = "Đang dọn dẹp bộ nhớ đệm WAL...";
        vi["Progress_BackupCopying"] = "Đang tạo bản sao lưu an toàn...";
        vi["Progress_BackupVerifying"] = "Đang kiểm tra tính toàn vẹn cơ sở dữ liệu...";
        vi["Progress_RestoreVerifying"] = "Đang xác thực cấu trúc tệp sao lưu...";
        vi["Progress_PleaseWait"] = "Vui lòng đợi trong giây lát...";
        vi["Action_Add"] = "Thêm mới";
        vi["Common_OperationCancelled"] = "Thao tác đã bị hủy.";
        vi["Common_ErrorPrefix"] = "Lỗi: {0}";
        vi["Common_FileReadError"] = "Lỗi đọc tệp: {0}";
        vi["Common_ParseError"] = "Lỗi phân tích: {0}";
        // Background Engine / Progress
        vi["Progress_EngineSubtitle"] = "Trình xử lý tác vụ nền Lexora";
        vi["Progress_Badge"] = "TIẾN ĐỘ";
        vi["Cefr_None"] = "Chưa phân loại";
        // Extended Learning Intelligence & CAT
        vi["Day_Unit"] = "ngày";
        // Phase 2 ErrorCodes (vi-VN)
        vi["LEX_DB_LOCKED"] = "Cơ sở dữ liệu đang bận. Vui lòng thử lại.";
        vi["LEX_DB_MIGRATION_FAILED"] = "Nâng cấp cấu trúc cơ sở dữ liệu thất bại.";
        vi["LEX_DB_BACKUP_INVALID"] = "Tệp sao lưu cơ sở dữ liệu không hợp lệ.";
        vi["LEX_IO_PATH_BLOCKED"] = "Đường dẫn tệp không hợp lệ hoặc bị chặn vì lý do bảo mật.";
        vi["LEX_IO_IMPORT_TOO_LARGE"] = "Tệp nhập vượt quá giới hạn dung lượng 20MB.";
        vi["LEX_IO_CONFIG_CORRUPTED"] = "Tệp cấu hình bị hỏng.";
        vi["LEX_SRS_INVALID_RATING"] = "Mức đánh giá ghi nhớ không hợp lệ.";
        vi["LEX_SRS_CARD_NOT_FOUND"] = "Không tìm thấy thẻ ôn tập.";
        vi["LEX_AUDIO_TTS_UNAVAILABLE"] = "Giọng đọc hệ thống hiện không khả dụng.";
        vi["LEX_NET_OFFLINE"] = "Không có kết nối mạng.";
        vi["IO_FILE_NOT_FOUND"] = "Không tìm thấy tệp được yêu cầu.";
        vi["IO_FILE_LOCKED"] = "Tệp đang được sử dụng bởi tiến trình khác.";
        vi["IO_PAYLOAD_TOO_LARGE"] = "Kích thước tệp vượt quá giới hạn cho phép (20MB).";
        vi["IO_INVALID_FORMAT"] = "Định dạng tệp không hợp lệ.";
        vi["IO_INVALID_SQLITE_HEADER"] = "Tệp không đúng định dạng cơ sở dữ liệu SQLite.";
        vi["IO_PATH_TRAVERSAL_BLOCKED"] = "Đường dẫn không hợp lệ hoặc vượt ra ngoài thư mục cho phép.";
        vi["OS_PERM_WRITE_DENIED"] = "Không có quyền ghi vào thư mục đích.";
        vi["OS_PERM_DPAPI_FAILED"] = "Không thể mã hóa hoặc giải mã dữ liệu bảo mật trên hệ thống.";
        vi["DB_CONNECTION_FAILED"] = "Không thể kết nối đến cơ sở dữ liệu.";
        vi["DB_LOCK_TIMEOUT"] = "Hết thời gian chờ mở khóa cơ sở dữ liệu.";
        vi["DB_CONSTRAINT_VIOLATION"] = "Dữ liệu vi phạm ràng buộc toàn vẹn.";
        vi["CONFLICT_VERSION_MISMATCH"] = "Phát hiện xung đột phiên bản dữ liệu.";
        vi["VALIDATION_EMPTY_INPUT"] = "Dữ liệu đầu vào không được để trống.";
        vi["VALIDATION_DUPLICATE_ENTRY"] = "Dữ liệu đã tồn tại trong hệ thống.";
        vi["VALIDATION_INVALID_FORMAT"] = "Dữ liệu không đúng định dạng yêu cầu.";
        vi["SRS_INVALID_RATING"] = "Mức đánh giá SRS không hợp lệ.";
        vi["SRS_CARD_NOT_FOUND"] = "Không tìm thấy thẻ ôn tập tương ứng.";
        vi["EXAM_NO_QUESTIONS_AVAILABLE"] = "Không đủ câu hỏi phù hợp để tạo bài thi.";
        vi["EXAM_SESSION_NOT_FOUND"] = "Không tìm thấy phiên thi thử.";
        vi["EXAM_CHECKPOINT_CORRUPTED"] = "Dữ liệu khôi phục phiên thi bị hỏng.";
        vi["AUDIO_TTS_UNAVAILABLE"] = "Không thể phát âm bằng giọng đọc hệ thống.";
        vi["AUDIO_INVALID_LOOP_RANGE"] = "Khoảng lặp A-B không hợp lệ.";
        vi["AUDIO_CACHE_FAILED"] = "Không thể lưu bộ nhớ đệm âm thanh.";
        vi["UPDATE_NETWORK_OFFLINE"] = "Không thể kiểm tra cập nhật khi ngoại tuyến.";
        vi["UPDATE_CHECK_FAILED"] = "Kiểm tra phiên bản mới thất bại.";
        vi["INTERNAL_UNEXPECTED_ERROR"] = "Đã xảy ra lỗi hệ thống không mong muốn.";
        vi["INTERNAL_TASK_CANCELLED"] = "Tác vụ đã được hủy theo yêu cầu.";
        vi["Selection_SelectedCount"] = "Đã chọn: {0}";
        vi["Action_ClearSelection"] = "Bỏ chọn";
        vi["Msg_ExportSuccess"] = "Xuất dữ liệu thành công!";
        vi["Homophones_BulkDeleteConfirmMessage"] = "Bạn có chắc chắn muốn xóa {0} nhóm từ đồng âm đã chọn?";
        vi["Storage_BulkDeleteConfirmMessage"] = "Bạn có chắc chắn muốn xóa {0} mục đã chọn khỏi Kho lưu trữ?";
        vi["Phrases_BulkDeleteConfirmMessage"] = "Bạn có chắc chắn muốn xóa {0} mẫu câu đã chọn?";
        vi["MemoryTips_BulkDeleteConfirmMessage"] = "Bạn có chắc chắn muốn xóa {0} mẹo ghi nhớ đã chọn?";
        vi["Action_ConfirmDelete"] = "Xác nhận xóa";
        vi["Progress_Completed"] = "Hoàn tất";
        vi["Progress_Cancelled"] = "Đã hủy";
        vi["Progress_Failed"] = "Thất bại";
        vi["Shared_Confirm"] = "Xác nhận";
        vi["Shared_Cancel"] = "Hủy";
        vi["Shared_Copy"] = "Sao chép";
        vi["Shared_Copied"] = "Đã sao chép";
        vi["Shared_CorrelationIdLabel"] = "Mã đối chiếu:";
        vi["Shared_EmptyDefaultTitle"] = "Chưa có dữ liệu";
        vi["Shared_EmptyDefaultDesc"] = "Thêm mục mới để bắt đầu học tập.";
        vi["Shared_ErrorDefaultTitle"] = "Không thể tải dữ liệu";
        vi["Shared_FilteredEmptyTitle"] = "Không tìm thấy kết quả phù hợp";
        vi["Shared_FilteredEmptyDesc"] = "Thử thay đổi từ khóa tìm kiếm hoặc đặt lại bộ lọc.";
        vi["Shared_ResetFilters"] = "Đặt lại bộ lọc";
        vi["Shared_Retry"] = "Thử lại";

        // ==========================================
        // Common — en-US (English)
        // ==========================================
        // App & Shell Navigation
        en["AppTitle"] = "Lexora - English Learning Manager";
        // Common Actions
        en["Action_Edit"] = "Edit";
        en["Action_Delete"] = "Delete";
        en["Action_Save"] = "Save";
        en["Action_Cancel"] = "Cancel";
        en["Action_Close"] = "Close";
        en["Action_Reset"] = "Reset";
        en["Action_Filter"] = "Filters";
        en["Action_Copy"] = "Copy";
        en["Action_Copied"] = "Copied!";
        en["Action_Select"] = "Select";
        en["Action_SelectMultiple"] = "Select Multiple";
        en["Action_SelectAll"] = "Select All";
        en["Action_DeselectAll"] = "Deselect All";
        en["Action_DeleteSelected"] = "Delete Selected ({0})";
        en["Action_CancelSelection"] = "Cancel Selection";
        en["Action_Refresh"] = "Refresh";
        en["Action_Export"] = "Export";
        en["Action_Import"] = "Import";
        en["Action_Back"] = "Back";
        // Toast Notifications
        en["Toast_SuccessTitle"] = "Success";
        en["Toast_ErrorTitle"] = "Error Occurred";
        en["Toast_WarningTitle"] = "Warning";
        en["Toast_InfoTitle"] = "Information";
        en["Toast_Close"] = "Dismiss";
        en["Status_Mastered"] = "Mastered";
        en["Status_Remembered"] = "Remembered";
        en["Status_Learning"] = "Learning";
        en["Status_ReviewDue"] = "Review Due";
        en["Status_NotRemembered"] = "Not Remembered";
        en["Status_New"] = "New";
        en["Exam_Name_Toeic"] = "TOEIC Preparation";
        en["Exam_Name_Vstep"] = "VSTEP B1-C1";
        en["Exam_Name_Ielts"] = "IELTS Academic";
        en["Exam_Name_General"] = "General Vocabulary";
        en["Exam_Target_Toeic"] = "Target score 600 - 850+";
        en["Exam_Target_Vstep"] = "Target level B1 - C1";
        en["Exam_Target_Ielts"] = "Target band 6.5 - 8.0+";
        en["Exam_Target_General"] = "Daily English Mastery";
        en["Action_NotRemembered"] = "Again";
        en["Action_Remembered"] = "Good";
        // Statuses
        // Calendar Days
        en["Day_Today"] = "Today";
        en["Day_Tomorrow"] = "Tomorrow";
        en["Day_Mon"] = "Mon";
        en["Day_Tue"] = "Tue";
        en["Day_Wed"] = "Wed";
        en["Day_Thu"] = "Thu";
        en["Day_Fri"] = "Fri";
        en["Day_Sat"] = "Sat";
        en["Day_Sun"] = "Sun";
        en["Export_OpenFile"] = "Open File";
        en["Export_OpenFolder"] = "Open Folder";
        en["Progress_SummaryFormatWithUpdated"] = "Imported: {0} | Updated: {1} | Skipped: {2} | Errors: {3}";
        // Newly Added Common Actions
        en["Action_View"] = "View";
        en["Action_Review"] = "Review";
        en["Action_Quiz"] = "Quiz";
        en["Action_More"] = "More";
        // Newly Added Splash Screen
        en["Splash_StepReady"] = "Ready";
        en["Splash_Tagline"] = "INTELLIGENT VOCABULARY & SPACED REPETITION";
        en["Splash_Initializing"] = "Initializing...";
        en["Splash_StatusErrorFormat"] = "Initialization error: {0}";
        en["Splash_StepVersionCheck"] = "Checking version";
        en["Splash_StepSqliteWal"] = "Initializing SQLite WAL";
        en["Splash_StepFsrsEngine"] = "Loading FSRS Engine";
        // Newly Added Time & Relative Formatting
        en["Time_JustNow"] = "Just now";
        en["Time_MinutesAgoFormat"] = "{0} min ago";
        en["Time_HoursAgoFormat"] = "{0} h ago";
        en["Time_Yesterday"] = "Yesterday";
        en["Time_DaysAgoFormat"] = "{0} d ago";
        en["Time_DaysShortFormat"] = "{0} d";
        en["Time_LessThanOneDay"] = "< 1 d";
        // Operation Progress & Loading
        en["Progress_ImportingTitle"] = "Importing Vocabulary Data";
        en["Progress_ExportingTitle"] = "Exporting Vocabulary Data";
        en["Progress_BackupTitle"] = "Creating Database Backup";
        en["Progress_RestoreTitle"] = "Restoring Database";
        en["Progress_GeneratingTestTitle"] = "Generating Practice Test";
        en["Progress_CompletedTitle"] = "Completed Successfully!";
        en["Progress_DefaultPreparing"] = "Preparing data...";
        en["Progress_CompletedSummary"] = "All data processed securely.";
        en["Progress_StatImported"] = "Imported";
        en["Progress_StatSkipped"] = "Skipped";
        en["Progress_StatError"] = "Errors";
        en["Common_Warning"] = "Warning";
        en["Common_Error"] = "Error";
        en["Common_Success"] = "Success";
        en["Progress_SummaryFormat"] = "Imported: {0} • Skipped: {1} • Errors: {2}";
        en["Progress_ReadingFile"] = "Reading and parsing file...";
        en["Progress_PreparingExport"] = "Extracting vocabulary records...";
        en["Progress_BackupFlushing"] = "Flushing database memory pools...";
        en["Progress_BackupCopying"] = "Creating secure database snapshot...";
        en["Progress_BackupVerifying"] = "Verifying database integrity...";
        en["Progress_RestoreVerifying"] = "Verifying backup header integrity...";
        en["Progress_PleaseWait"] = "Please wait a moment...";
        en["Action_Add"] = "Add New";
        en["Common_OperationCancelled"] = "Operation was cancelled.";
        en["Common_ErrorPrefix"] = "Error: {0}";
        en["Common_FileReadError"] = "File read error: {0}";
        en["Common_ParseError"] = "Parsing error: {0}";
        // Background Engine / Progress
        en["Progress_EngineSubtitle"] = "Lexora Background Task Engine";
        en["Progress_Badge"] = "PROGRESS";
        en["Cefr_None"] = "Unclassified";
        // Extended Learning Intelligence & CAT
        en["Day_Unit"] = "days";
        // Phase 2 ErrorCodes (en-US)
        en["LEX_DB_LOCKED"] = "The database is currently busy. Please try again.";
        en["LEX_DB_MIGRATION_FAILED"] = "Database schema migration failed.";
        en["LEX_DB_BACKUP_INVALID"] = "The database backup file is invalid.";
        en["LEX_IO_PATH_BLOCKED"] = "File path is invalid or blocked for security reasons.";
        en["LEX_IO_IMPORT_TOO_LARGE"] = "Import file exceeds the 20MB size limit.";
        en["LEX_IO_CONFIG_CORRUPTED"] = "Configuration file is corrupted.";
        en["LEX_SRS_INVALID_RATING"] = "Invalid spaced repetition rating.";
        en["LEX_SRS_CARD_NOT_FOUND"] = "Review card not found.";
        en["LEX_AUDIO_TTS_UNAVAILABLE"] = "System text-to-speech voice is unavailable.";
        en["LEX_NET_OFFLINE"] = "No network connection available.";
        en["IO_FILE_NOT_FOUND"] = "The requested file was not found.";
        en["IO_FILE_LOCKED"] = "The file is currently locked by another process.";
        en["IO_PAYLOAD_TOO_LARGE"] = "File size exceeds the allowed 20MB limit.";
        en["IO_INVALID_FORMAT"] = "Invalid file format.";
        en["IO_INVALID_SQLITE_HEADER"] = "File is not a valid SQLite database.";
        en["IO_PATH_TRAVERSAL_BLOCKED"] = "File path is outside the allowed root directory.";
        en["OS_PERM_WRITE_DENIED"] = "Write permission denied for the target directory.";
        en["OS_PERM_DPAPI_FAILED"] = "Failed to encrypt or decrypt protected system data.";
        en["DB_CONNECTION_FAILED"] = "Failed to connect to the database.";
        en["DB_LOCK_TIMEOUT"] = "Database lock wait timed out.";
        en["DB_CONSTRAINT_VIOLATION"] = "Data violates an integrity constraint.";
        en["CONFLICT_VERSION_MISMATCH"] = "A data version conflict occurred.";
        en["VALIDATION_EMPTY_INPUT"] = "Required input cannot be empty.";
        en["VALIDATION_DUPLICATE_ENTRY"] = "A duplicate entry already exists.";
        en["VALIDATION_INVALID_FORMAT"] = "Input format is invalid.";
        en["SRS_INVALID_RATING"] = "Invalid SRS rating value.";
        en["SRS_CARD_NOT_FOUND"] = "Corresponding review card was not found.";
        en["EXAM_NO_QUESTIONS_AVAILABLE"] = "Not enough matching items to generate the exam.";
        en["EXAM_SESSION_NOT_FOUND"] = "Exam simulation session was not found.";
        en["EXAM_CHECKPOINT_CORRUPTED"] = "Saved exam checkpoint data is corrupted.";
        en["AUDIO_TTS_UNAVAILABLE"] = "System speech synthesis is unavailable.";
        en["AUDIO_INVALID_LOOP_RANGE"] = "Invalid A-B loop time range.";
        en["AUDIO_CACHE_FAILED"] = "Failed to cache pronunciation audio.";
        en["UPDATE_NETWORK_OFFLINE"] = "Cannot check for updates while offline.";
        en["UPDATE_CHECK_FAILED"] = "Checking for updates failed.";
        en["INTERNAL_UNEXPECTED_ERROR"] = "An unexpected internal error occurred.";
        en["INTERNAL_TASK_CANCELLED"] = "The operation was cancelled.";
        en["Selection_SelectedCount"] = "Selected: {0}";
        en["Action_ClearSelection"] = "Clear";
        en["Msg_ExportSuccess"] = "Exported successfully!";
        en["Homophones_BulkDeleteConfirmMessage"] = "Are you sure you want to delete {0} selected homophone groups?";
        en["Storage_BulkDeleteConfirmMessage"] = "Are you sure you want to remove {0} selected items from Learning Storage?";
        en["Phrases_BulkDeleteConfirmMessage"] = "Are you sure you want to delete {0} selected phrases?";
        en["MemoryTips_BulkDeleteConfirmMessage"] = "Are you sure you want to delete {0} selected memory tips?";
        en["Action_ConfirmDelete"] = "Confirm Delete";
        en["Progress_Completed"] = "Completed";
        en["Progress_Cancelled"] = "Cancelled";
        en["Progress_Failed"] = "Failed";
        en["Shared_Confirm"] = "Confirm";
        en["Shared_Cancel"] = "Cancel";
        en["Shared_Copy"] = "Copy";
        en["Shared_Copied"] = "Copied";
        en["Shared_CorrelationIdLabel"] = "Correlation ID:";
        en["Shared_EmptyDefaultTitle"] = "No items yet";
        en["Shared_EmptyDefaultDesc"] = "Add a new item to get started.";
        en["Shared_ErrorDefaultTitle"] = "Unable to load data";
        en["Shared_FilteredEmptyTitle"] = "No matching results";
        en["Shared_FilteredEmptyDesc"] = "Try adjusting your search query or resetting filters.";
        en["Shared_ResetFilters"] = "Reset Filters";
        en["Shared_Retry"] = "Retry";
    }
}
