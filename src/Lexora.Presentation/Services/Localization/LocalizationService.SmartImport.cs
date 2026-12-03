namespace Lexora.Presentation.Services;

public partial class LocalizationService
{
    private static void RegisterSmartImport(Dictionary<string, string> vi, Dictionary<string, string> en)
    {
        // ==========================================
        // SmartImport — vi-VN (Tiếng Việt)
        // ==========================================
        vi["SmartImport_Title"] = "Nhập dữ liệu thông minh";
        vi["SmartImport_Subtitle"] = "Tự động nhận diện định dạng JSON, CSV, TXT (Anki, Quizlet, Cambridge)";
        vi["SmartImport_AnalyzeBtn"] = "Phân tích & Xem trước";
        vi["SmartImport_TabFile"] = "Tệp tin";
        vi["SmartImport_TabPaste"] = "Dán văn bản";
        vi["SmartImport_BrowseFile"] = "Chọn tệp từ máy...";
        vi["SmartImport_SelectedFile"] = "Tệp đã chọn: {0}";
        vi["SmartImport_PastePlaceholder"] = "Dán nội dung JSON, CSV hoặc danh sách từ vựng/ngữ pháp (dạng Tab, gạch ngang, hai chấm) vào đây...";
        vi["SmartImport_PasteFromClipboard"] = "Dán từ bộ nhớ tạm";
        vi["SmartImport_ViewSample"] = "Xem / Tải file mẫu";
        vi["SmartImport_ConflictTitle"] = "Nếu từ vựng đã tồn tại trong cơ sở dữ liệu:";
        vi["SmartImport_ConflictSkip"] = "Bỏ qua (Giữ dữ liệu cũ)";
        vi["SmartImport_ConflictOverwrite"] = "Cập nhật & Gộp nghĩa mới";
        vi["SmartImport_ConflictSkipTooltip"] = "Giữ nguyên các từ vựng đã có trong từ điển, không ghi đè dữ liệu cũ";
        vi["SmartImport_ConflictOverwriteTooltip"] = "Cập nhật và bổ sung các tầng nghĩa, câu ví dụ mới vào từ vựng đã có";
        vi["SmartImport_MetricTotal"] = "Tổng số";
        vi["SmartImport_MetricValid"] = "Hợp lệ";
        vi["SmartImport_MetricDuplicates"] = "Trùng lặp";
        vi["SmartImport_MetricErrors"] = "Lỗi/Thiếu";
        vi["SmartImport_BackBtn"] = "Quay lại";
        vi["SmartImport_SelectAll"] = "Chọn tất cả";
        vi["SmartImport_DoneBtn"] = "Hoàn tất";
        vi["SmartImport_CommitSuccess"] = "Nhập dữ liệu thành công!";
        vi["SmartImport_LineCount"] = "{0} dòng, {1} ký tự";
        vi["SmartImport_PagingFormat"] = "{0} - {1} / {2} (Trang {3}/{4})";
        vi["SmartImport_FormatDetected"] = "Định dạng nhận diện: {0}";
        vi["SmartImport_FormatUnknown"] = "Chưa nhận diện được định dạng";
        vi["SmartImport_NoContent"] = "Vui lòng chọn tệp hoặc dán nội dung để nhập.";
        vi["SmartImport_ImportedCount"] = "Thêm mới: {0}";
        vi["SmartImport_UpdatedCount"] = "Cập nhật: {0}";
        vi["SmartImport_SkippedCount"] = "Bỏ qua: {0}";
        vi["SmartImport_ErrorCount"] = "Lỗi: {0}";
        vi["SmartImport_ErrorTitleFormat"] = "Lỗi: {0}";
        vi["SmartImport_StatusInvalid"] = "Thiếu dữ liệu";
        vi["SmartImport_StatusDuplicate"] = "Đã có";
        vi["SmartImport_StatusValid"] = "Hợp lệ";
        vi["SmartImport_StatusOverwrite"] = "Cập nhật";
        vi["SmartImport_CommitBtn"] = "Tiến hành nhập ({0} mục)";
        vi["SmartImport_NoSelectedItems"] = "Vui lòng chọn ít nhất một từ vựng để nhập vào hệ thống.";
        vi["SmartImport_ReportBack"] = "Quay lại kiểm tra";
        // Smart Import / Export Additions
        vi["SmartImport_Importing"] = "Đang xử lý và lưu vào cơ sở dữ liệu...";
        vi["SmartImport_UnsupportedFileType"] = "Định dạng tệp không được hỗ trợ ({0}). Vui lòng chọn tệp .json, .csv, .tsv, hoặc .txt.";
        vi["SmartImport_FileTooLarge"] = "Tệp vượt quá kích thước cho phép (tối đa 20 MB).";
        vi["SmartImport_BinaryFileError"] = "Tệp chứa dữ liệu nhị phân không hợp lệ. Vui lòng chọn tệp văn bản.";
        vi["SmartImport_DragDropHint"] = "hoặc kéo thả tệp JSON, CSV, TSV, TXT vào đây";
        vi["SmartImport_InputDataLabel"] = "Nội dung dữ liệu:";
        vi["SmartImport_Cancelling"] = "Đang hủy tiến trình...";
        vi["SmartImport_CancelledTitle"] = "Đã hủy nhập dữ liệu bởi người dùng.";
        // Smart Import Wizard
        vi["SmartImport_Step1_Source"] = "1. Nguồn dữ liệu";
        vi["SmartImport_ClearPaste"] = "Xoá ô nhập";
        vi["SmartImport_InsertSample"] = "Dán mẫu chuẩn";
        vi["SmartImport_ClearQuick"] = "Xóa nhanh";
        vi["SmartImport_Step2_Preview"] = "Xem trước & Kiểm tra";
        vi["SmartImport_Step3_Results"] = "Kết quả";
        vi["SmartImport_SampleJson"] = "Mẫu JSON";
        vi["SmartImport_SampleCsv"] = "Mẫu CSV";
        vi["SmartImport_SampleTxt"] = "Mẫu TXT / Anki / Quizlet";
        vi["SmartImport_DragDropCaption"] = "Thả tệp để nhập thông minh";
        vi["SmartImport_Toast_Success"] = "Đã nhập thành công {0} mục dữ liệu!";

        // ==========================================
        // SmartImport — en-US (English)
        // ==========================================
        en["SmartImport_Title"] = "Smart Data Import";
        en["SmartImport_Subtitle"] = "Auto-detects JSON, CSV, TXT (Anki, Quizlet, Cambridge)";
        en["SmartImport_AnalyzeBtn"] = "Analyze & Preview";
        en["SmartImport_TabFile"] = "File";
        en["SmartImport_TabPaste"] = "Paste Text";
        en["SmartImport_BrowseFile"] = "Browse File...";
        en["SmartImport_SelectedFile"] = "Selected File: {0}";
        en["SmartImport_PastePlaceholder"] = "Paste JSON, CSV, or vocabulary/grammar list (Tab-delimited, hyphens, colons) here...";
        en["SmartImport_PasteFromClipboard"] = "Paste from Clipboard";
        en["SmartImport_ViewSample"] = "View / Download Sample";
        en["SmartImport_ConflictTitle"] = "If word already exists in database:";
        en["SmartImport_ConflictSkip"] = "Skip (Keep existing)";
        en["SmartImport_ConflictOverwrite"] = "Update & Merge new meanings";
        en["SmartImport_ConflictSkipTooltip"] = "Keep existing words in database without overwriting";
        en["SmartImport_ConflictOverwriteTooltip"] = "Update and merge new definitions and examples into existing words";
        en["SmartImport_MetricTotal"] = "Total";
        en["SmartImport_MetricValid"] = "Valid";
        en["SmartImport_MetricDuplicates"] = "Duplicate";
        en["SmartImport_MetricErrors"] = "Errors";
        en["SmartImport_BackBtn"] = "Back";
        en["SmartImport_SelectAll"] = "Select All";
        en["SmartImport_DoneBtn"] = "Done";
        en["SmartImport_CommitSuccess"] = "Import completed successfully!";
        en["SmartImport_LineCount"] = "{0} lines, {1} characters";
        en["SmartImport_PagingFormat"] = "{0} - {1} / {2} (Page {3}/{4})";
        en["SmartImport_FormatDetected"] = "Detected Format: {0}";
        en["SmartImport_FormatUnknown"] = "Format not recognized yet";
        en["SmartImport_NoContent"] = "Please select a file or paste content to import.";
        en["SmartImport_ImportedCount"] = "Added: {0}";
        en["SmartImport_UpdatedCount"] = "Updated: {0}";
        en["SmartImport_SkippedCount"] = "Skipped: {0}";
        en["SmartImport_ErrorCount"] = "Errors: {0}";
        en["SmartImport_ErrorTitleFormat"] = "Error: {0}";
        en["SmartImport_StatusInvalid"] = "Missing Data";
        en["SmartImport_StatusDuplicate"] = "Exists";
        en["SmartImport_StatusValid"] = "Valid";
        en["SmartImport_StatusOverwrite"] = "Update";
        en["SmartImport_CommitBtn"] = "Import Selected ({0} items)";
        en["SmartImport_NoSelectedItems"] = "Please select at least one item to import.";
        en["SmartImport_ReportBack"] = "Back to Review";
        // Smart Import / Export Additions
        en["SmartImport_Importing"] = "Importing into database...";
        en["SmartImport_UnsupportedFileType"] = "Unsupported file format ({0}). Please choose a .json, .csv, .tsv, or .txt file.";
        en["SmartImport_FileTooLarge"] = "File exceeds maximum allowed size (20 MB).";
        en["SmartImport_BinaryFileError"] = "File contains invalid binary data. Please choose a valid text file.";
        en["SmartImport_DragDropHint"] = "or drag and drop (.json, .csv, .tsv, .txt) file here";
        en["SmartImport_InputDataLabel"] = "Data content:";
        en["SmartImport_Cancelling"] = "Cancelling import...";
        en["SmartImport_CancelledTitle"] = "Import cancelled by user.";
        // Smart Import Wizard
        en["SmartImport_Step1_Source"] = "1. Data Source";
        en["SmartImport_ClearPaste"] = "Clear Text";
        en["SmartImport_InsertSample"] = "Insert Sample";
        en["SmartImport_ClearQuick"] = "Quick Clear";
        en["SmartImport_Step2_Preview"] = "Preview & Validate";
        en["SmartImport_Step3_Results"] = "Results";
        en["SmartImport_SampleJson"] = "Sample JSON";
        en["SmartImport_SampleCsv"] = "Sample CSV";
        en["SmartImport_SampleTxt"] = "Sample TXT / Anki / Quizlet";
        en["SmartImport_DragDropCaption"] = "Drop file to smart import";
        en["SmartImport_Toast_Success"] = "Successfully imported {0} items!";
    }
}
