namespace AcceptanceSystem.Application.Common.Models;

public sealed record Error(string Code, string Message)
{
    public static readonly Error None = new(string.Empty, string.Empty);

    public static readonly Error InvalidCredentials = new("Auth.InvalidCredentials", "Invalid email or password.");
    public static readonly Error UserDeactivated = new("Auth.UserDeactivated", "User account is deactivated.");
    public static readonly Error InvalidRefreshToken = new("Auth.InvalidRefreshToken", "Refresh token is invalid or expired.");
    public static readonly Error EmailAlreadyExists = new("User.EmailAlreadyExists", "A user with this email already exists.");
    public static readonly Error UserNotFound = new("User.NotFound", "User not found.");

    public static readonly Error ContractNotFound = new("Contract.NotFound", "Contract not found.");
    public static readonly Error ContractAccessDenied = new("Contract.AccessDenied", "You do not have access to this contract.");
    public static readonly Error ContractHasActiveTasks = new("Contract.HasActiveTasks", "Cannot delete contract with active tasks.");

    public static readonly Error StageNotFound = new("Stage.NotFound", "Stage not found.");
    public static readonly Error StageCompleted = new("Stage.Completed", "Stage is already completed.");
    public static readonly Error StageNotFirstForRP = new("Stage.NotFirstForRP", "RP can only create a task on the first open stage; a later stage can be chosen by MP or Admin.");

    public static readonly Error TaskNotFound = new("Task.NotFound", "Task not found.");
    public static readonly Error TaskAccessDenied = new("Task.AccessDenied", "You do not have access to this task.");
    public static readonly Error TaskSlotBlocked = new("Task.SlotBlocked", "The selected dates are blocked by another task within the ±3 working day buffer.");
    public static readonly Error TaskSlotNotWorkingDay = new("Task.SlotNotWorkingDay", "Start and end dates must be working days.");
    public static readonly Error TaskCannotModify = new("Task.CannotModify", "Cannot modify task in its current status.");
    public static readonly Error TaskInvalidTransition = new("Task.InvalidTransition", "This status transition is not allowed.");
    public static readonly Error TaskOneActivePerContract = new("Task.OneActivePerContract", "Only one active task per contract is allowed for this user.");
    public static readonly Error TaskReworkRequired = new("Task.ReworkRequired", "This stage has a task with comments; create a rework instead of a new task.");
    public static readonly Error TaskNotActive = new("Task.NotActive", "Task is not in Active status.");
    public static readonly Error TaskNotApproved = new("Task.NotApproved", "Task is not in Approved status.");
    public static readonly Error TaskAlreadyHasSubTasks = new("Task.AlreadyHasSubTasks", "Task already has subtasks.");
    public static readonly Error TaskNotInCommentsReview = new("Task.NotInCommentsReview", "Task is not awaiting comments legitimacy review.");
    public static readonly Error CommentVerdictsIncomplete = new("Task.CommentVerdictsIncomplete", "Each comment must be reviewed: confirm or dismiss every one.");
    public static readonly Error TaskNotInPsiPlanning = new("Task.NotInPsiPlanning", "Task is not awaiting PSI date planning.");
    public static readonly Error TaskNotInPsiDatesValidation = new("Task.NotInPsiDatesValidation", "Task has no proposed PSI dates awaiting validation.");
    public static readonly Error TaskNotPsiScheduled = new("Task.NotPsiScheduled", "Task is not in the scheduled PSI stage.");

    public static readonly Error SubTaskNotFound = new("SubTask.NotFound", "Subtask not found.");
    public static readonly Error SubTaskAccessDenied = new("SubTask.AccessDenied", "You do not have access to this subtask.");
    public static readonly Error SubTaskNotPending = new("SubTask.NotPending", "Subtask is not in Pending status.");
    public static readonly Error SubTaskTaskNotReady = new("SubTask.TaskNotReady", "Subtasks are not available until the task assignment is finalized.");
    public static readonly Error SubTaskMissingRoles = new("SubTask.MissingRoles", "All required roles must be assigned a subtask.");
    public static readonly Error SubTaskAssigneeNotFound = new("SubTask.AssigneeNotFound", "Assignee not found.");
    public static readonly Error SubTaskAssigneeRoleMismatch = new("SubTask.AssigneeRoleMismatch", "Assignee role does not match subtask role.");
    public static readonly Error RoleLeadMissing = new("SubTask.RoleLeadMissing", "No active lead assigned for a required role. Assign role leads first.");
    public static readonly Error NoDefaultSubTaskTemplates = new("SubTask.NoDefaultTemplates", "No default subtask templates configured. Seed or create default templates first.");

    public static readonly Error MinorCommentNotOpen = new("SubTask.MinorCommentNotOpen", "This is not an open minor remark awaiting an answer.");
    public static readonly Error MinorCommentNotAnswered = new("SubTask.MinorCommentNotAnswered", "This minor remark has not been answered by the RP yet.");
    public static readonly Error MinorRemediationNotPendingDecision = new("SubTask.MinorRemediationNotPendingDecision", "This minor remark is not awaiting a manager decision.");
    public static readonly Error SubTaskNotPsi = new("SubTask.NotPsi", "This is not a PSI subtask.");
    public static readonly Error SubTaskIsPsi = new("SubTask.IsPsi", "PSI subtasks must be decided via the PSI decision endpoint.");

    public static readonly Error TaskCannotAddSubTask = new("Task.CannotAddSubTask", "Cannot add subtasks to task in its current status.");
    public static readonly Error TaskAssignmentNotEditable = new("Task.AssignmentNotEditable", "Subtask assignment can be edited only while the task is Approved, Validated or Active.");
    public static readonly Error SubTaskAssignmentEmpty = new("SubTask.AssignmentEmpty", "At least one subtask is required to put the task into work.");
    public static readonly Error SubTaskScheduleOutsideTaskWindow = new("SubTask.ScheduleOutsideWindow", "Subtask period must be within the task planned window.");

    public static readonly Error SubTaskTemplateNotFound = new("SubTaskTemplate.NotFound", "Subtask template not found.");
    public static readonly Error SubTaskTemplateIsDefault = new("SubTaskTemplate.IsDefault", "Default templates cannot be deleted.");

    public static readonly Error DocumentTypeNotFound = new("DocumentType.NotFound", "Document type not found.");
    public static readonly Error DocumentTypeInUse = new("DocumentType.InUse", "Cannot delete a document type assigned to task files. Deactivate it instead.");

    public static readonly Error FileNotFound = new("File.NotFound", "File not found.");
    public static readonly Error FileAccessDenied = new("File.AccessDenied", "You do not have access to manage files for this item.");
    public static readonly Error FileInvalidKind = new("File.InvalidKind", "Document kind must be set for stage documents and omitted for task or subtask attachments.");
    public static readonly Error FileInvalidExtension = new("File.InvalidExtension", "File extension is not allowed. Allowed: pdf, docx, doc, xlsx, xls, png, jpg, jpeg.");
    public static readonly Error FileTooLarge = new("File.TooLarge", "File exceeds the 50MB size limit.");
    public static readonly Error FileStorageError = new("File.StorageError", "Failed to save file to storage.");
    public static readonly Error AttachmentNotTaskDocument = new("File.NotTaskDocument", "Document type can be assigned only to task attachments.");

    public static readonly Error UserAccessDenied = new("User.AccessDenied", "Only administrators can manage users.");
    public static readonly Error UserCannotModifySelf = new("User.CannotModifySelf", "Administrators cannot change their own role or deactivate themselves.");
    public static readonly Error ContractNumberAlreadyExists = new("Contract.NumberAlreadyExists", "A contract with this number already exists.");

    public static readonly Error StageAccessDenied = new("Stage.AccessDenied", "You do not have access to this stage.");
    public static readonly Error StageHasActiveTasks = new("Stage.HasActiveTasks", "Cannot delete stage with active tasks.");

    public static readonly Error NotificationNotFound = new("Notification.NotFound", "Notification not found.");
    public static readonly Error NotificationAccessDenied = new("Notification.AccessDenied", "You do not have access to this notification.");
}
