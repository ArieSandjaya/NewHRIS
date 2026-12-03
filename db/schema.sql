-- Generated from OrangeHRM 5.9.1 Doctrine entities. Do not edit by hand.
SET FOREIGN_KEY_CHECKS=0;

-- plugin: Admin  entity: Country
CREATE TABLE `hs_hr_country` (
  `cou_code` VARCHAR(2) NOT NULL DEFAULT '',
  `name` VARCHAR(80) NOT NULL DEFAULT '',
  `cou_name` VARCHAR(80) NOT NULL DEFAULT '',
  `iso3` VARCHAR(3) NULL,
  `numcode` SMALLINT NULL,
  PRIMARY KEY (`cou_code`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Admin  entity: CurrencyType
CREATE TABLE `hs_hr_currency_type` (
  `code` INT NOT NULL DEFAULT 0,
  `currency_id` VARCHAR(3) NOT NULL,
  `currency_name` VARCHAR(70) NOT NULL DEFAULT '',
  PRIMARY KEY (`currency_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Admin  entity: Province
CREATE TABLE `hs_hr_province` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `province_name` VARCHAR(40) NOT NULL DEFAULT '',
  `province_code` VARCHAR(2) NOT NULL DEFAULT '',
  `cou_code` VARCHAR(2) NOT NULL DEFAULT 'us',
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Admin  entity: Education
CREATE TABLE `ohrm_education` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `name` VARCHAR(100) NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Admin  entity: EmailConfiguration
CREATE TABLE `ohrm_email_configuration` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `mail_type` VARCHAR(50) NULL,
  `sent_as` VARCHAR(250) NOT NULL,
  `smtp_host` VARCHAR(250) NULL,
  `smtp_port` INT NULL,
  `smtp_username` VARCHAR(250) NULL,
  `smtp_password` VARCHAR(512) NULL,
  `smtp_auth_type` VARCHAR(50) NULL,
  `smtp_security_type` VARCHAR(50) NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Admin  entity: EmailNotification
CREATE TABLE `ohrm_email_notification` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `name` VARCHAR(100) NOT NULL,
  `is_enable` INT NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Admin  entity: EmailSubscriber
CREATE TABLE `ohrm_email_subscriber` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `name` VARCHAR(100) NOT NULL,
  `email` VARCHAR(100) NOT NULL,
  `notification_id` INT NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Admin  entity: EmploymentStatus
CREATE TABLE `ohrm_employment_status` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `name` VARCHAR(60) NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Admin  entity: JobCategory
CREATE TABLE `ohrm_job_category` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `name` VARCHAR(60) NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Admin  entity: JobSpecificationAttachment
CREATE TABLE `ohrm_job_specification_attachment` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `file_name` VARCHAR(200) NOT NULL,
  `file_type` VARCHAR(200) NULL,
  `file_size` INT NOT NULL,
  `file_content` LONGBLOB NULL,
  `job_title_id` INT NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Admin  entity: JobTitle
CREATE TABLE `ohrm_job_title` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `job_title` VARCHAR(100) NOT NULL,
  `job_description` VARCHAR(400) NULL,
  `note` VARCHAR(400) NULL,
  `is_deleted` TINYINT(1) NULL DEFAULT 0,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Admin  entity: Language
CREATE TABLE `ohrm_language` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `name` VARCHAR(120) NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Admin  entity: License
CREATE TABLE `ohrm_license` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `name` VARCHAR(100) NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Admin  entity: Location
CREATE TABLE `ohrm_location` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `name` VARCHAR(110) NOT NULL,
  `province` VARCHAR(60) NULL,
  `city` VARCHAR(60) NULL,
  `address` VARCHAR(255) NULL,
  `zip_code` VARCHAR(35) NULL,
  `phone` VARCHAR(35) NULL,
  `fax` VARCHAR(35) NULL,
  `notes` VARCHAR(255) NULL,
  `country_code` VARCHAR(2) NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Admin  entity: Membership
CREATE TABLE `ohrm_membership` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `name` VARCHAR(100) NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Admin  entity: Nationality
CREATE TABLE `ohrm_nationality` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `name` VARCHAR(100) NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Admin  entity: OperationalCountry
CREATE TABLE `ohrm_operational_country` (
  `id` INT UNSIGNED NOT NULL AUTO_INCREMENT,
  `country_code` VARCHAR(2) NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Admin  entity: Organization
CREATE TABLE `ohrm_organization_gen_info` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `name` VARCHAR(100) NOT NULL,
  `tax_id` VARCHAR(30) NULL,
  `registration_number` VARCHAR(30) NULL,
  `phone` VARCHAR(30) NULL,
  `fax` VARCHAR(30) NULL,
  `email` VARCHAR(30) NULL,
  `country` VARCHAR(30) NULL,
  `province` VARCHAR(30) NULL,
  `city` VARCHAR(30) NULL,
  `zip_code` VARCHAR(30) NULL,
  `street1` VARCHAR(100) NULL,
  `street2` VARCHAR(100) NULL,
  `note` VARCHAR(255) NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Admin  entity: PayGrade
CREATE TABLE `ohrm_pay_grade` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `name` VARCHAR(60) NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Admin  entity: PayGradeCurrency
CREATE TABLE `ohrm_pay_grade_currency` (
  `min_salary` DOUBLE NULL,
  `max_salary` DOUBLE NULL,
  `pay_grade_id` INT NOT NULL,
  `currency_id` VARCHAR(3) NOT NULL DEFAULT '',
  PRIMARY KEY (`pay_grade_id`, `currency_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Admin  entity: Skill
CREATE TABLE `ohrm_skill` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `name` VARCHAR(120) NULL,
  `description` LONGTEXT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Admin  entity: Subunit
CREATE TABLE `ohrm_subunit` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `name` VARCHAR(100) NOT NULL,
  `unit_id` VARCHAR(100) NULL,
  `description` VARCHAR(400) NULL,
  `lft` SMALLINT UNSIGNED NULL,
  `rgt` SMALLINT UNSIGNED NULL,
  `level` SMALLINT UNSIGNED NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Admin  entity: WorkShift
CREATE TABLE `ohrm_work_shift` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `name` VARCHAR(250) NOT NULL,
  `hours_per_day` DECIMAL(4,2) NOT NULL,
  `start_time` TIME NOT NULL,
  `end_time` TIME NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Attendance  entity: AttendanceRecord
CREATE TABLE `ohrm_attendance_record` (
  `id` BIGINT NOT NULL AUTO_INCREMENT,
  `punch_in_utc_time` DATETIME NULL,
  `punch_in_note` VARCHAR(255) NULL,
  `punch_in_time_offset` VARCHAR(255) NULL,
  `punch_in_timezone_name` VARCHAR(100) NULL,
  `punch_in_user_time` DATETIME NULL,
  `punch_out_utc_time` DATETIME NULL,
  `punch_out_note` VARCHAR(255) NULL,
  `punch_out_time_offset` VARCHAR(255) NULL,
  `punch_out_timezone_name` VARCHAR(100) NULL,
  `punch_out_user_time` DATETIME NULL,
  `state` VARCHAR(255) NOT NULL,
  `employee_id` INT NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Authentication  entity: EnforcePasswordRequest
CREATE TABLE `ohrm_enforce_password` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `enforce_request_date` DATETIME NULL,
  `reset_code` VARCHAR(200) NOT NULL,
  `expired` TINYINT(1) NOT NULL DEFAULT 0,
  `user_id` INT NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Authentication  entity: LoginLog
CREATE TABLE `ohrm_login` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `user_id` BIGINT NOT NULL,
  `user_name` VARCHAR(255) NULL,
  `user_role_name` LONGTEXT NOT NULL,
  `user_role_predefined` INT NOT NULL,
  `login_time` DATETIME NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Authentication  entity: ResetPasswordRequest
CREATE TABLE `ohrm_reset_password` (
  `id` BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  `reset_email` VARCHAR(60) NOT NULL,
  `reset_request_date` DATETIME NOT NULL,
  `reset_code` VARCHAR(200) NOT NULL,
  `expired` TINYINT(1) NOT NULL DEFAULT 1,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Authentication  entity: UserAuthProvider
CREATE TABLE `ohrm_user_auth_provider` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `provider_type` INT NOT NULL,
  `ldap_user_hash` VARCHAR(255) NULL,
  `ldap_user_dn` VARCHAR(255) NULL,
  `ldap_user_unique_id` VARCHAR(255) NULL,
  `user_id` INT NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Buzz  entity: BuzzComment
CREATE TABLE `ohrm_buzz_comment` (
  `id` BIGINT NOT NULL AUTO_INCREMENT,
  `number_of_likes` INT NULL,
  `comment_text` LONGTEXT NULL,
  `comment_utc_time` DATETIME NOT NULL,
  `updated_utc_time` DATETIME NULL,
  `share_id` BIGINT NOT NULL,
  `employee_number` INT NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Buzz  entity: BuzzLikeOnComment
CREATE TABLE `ohrm_buzz_like_on_comment` (
  `id` BIGINT NOT NULL AUTO_INCREMENT,
  `like_utc_time` DATETIME NOT NULL,
  `comment_id` BIGINT NOT NULL,
  `employee_number` INT NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Buzz  entity: BuzzLikeOnShare
CREATE TABLE `ohrm_buzz_like_on_share` (
  `id` BIGINT NOT NULL AUTO_INCREMENT,
  `like_utc_time` DATETIME NOT NULL,
  `share_id` BIGINT NOT NULL,
  `employee_number` INT NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Buzz  entity: BuzzLink
CREATE TABLE `ohrm_buzz_link` (
  `id` BIGINT NOT NULL AUTO_INCREMENT,
  `link` LONGTEXT NOT NULL,
  `original_link` LONGTEXT NULL,
  `post_id` BIGINT NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Buzz  entity: BuzzPhoto
CREATE TABLE `ohrm_buzz_photo` (
  `id` BIGINT NOT NULL AUTO_INCREMENT,
  `photo` LONGBLOB NULL,
  `filename` VARCHAR(100) NULL,
  `file_type` VARCHAR(50) NULL,
  `size` VARCHAR(20) NULL,
  `width` VARCHAR(20) NULL,
  `height` VARCHAR(20) NULL,
  `post_id` BIGINT NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Buzz  entity: BuzzPost
CREATE TABLE `ohrm_buzz_post` (
  `id` BIGINT NOT NULL AUTO_INCREMENT,
  `text` LONGTEXT NULL,
  `post_utc_time` DATETIME NOT NULL,
  `updated_utc_time` DATETIME NULL,
  `employee_number` INT NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Buzz  entity: BuzzShare
CREATE TABLE `ohrm_buzz_share` (
  `id` BIGINT NOT NULL AUTO_INCREMENT,
  `number_of_likes` INT NULL,
  `number_of_comments` INT NULL,
  `type` SMALLINT NOT NULL,
  `text` LONGTEXT NULL,
  `share_utc_time` DATETIME NOT NULL,
  `updated_utc_time` DATETIME NULL,
  `post_id` BIGINT NOT NULL,
  `employee_number` INT NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Claim  entity: ClaimAttachment
CREATE TABLE `ohrm_claim_attachment` (
  `request_id` INT NOT NULL,
  `eattach_id` BIGINT NOT NULL,
  `eattach_size` INT NULL DEFAULT 0,
  `eattach_desc` VARCHAR(1000) NULL,
  `eattach_filename` VARCHAR(1000) NULL,
  `eattach_attachment` LONGBLOB NULL,
  `eattach_type` VARCHAR(200) NULL,
  `attached_time` DATETIME NULL,
  `attached_by` INT NULL,
  PRIMARY KEY (`request_id`, `eattach_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Claim  entity: ClaimEvent
CREATE TABLE `ohrm_claim_event` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `name` VARCHAR(100) NOT NULL,
  `description` LONGTEXT NULL,
  `status` TINYINT(1) NULL,
  `is_deleted` TINYINT(1) NOT NULL DEFAULT 0,
  `added_by` INT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Claim  entity: ClaimRequest
CREATE TABLE `ohrm_claim_request` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `reference_id` VARCHAR(255) NOT NULL,
  `description` VARCHAR(1000) NULL,
  `is_deleted` TINYINT(1) NOT NULL DEFAULT 0,
  `status` VARCHAR(255) NULL,
  `created_date` DATETIME NULL,
  `submitted_date` DATETIME NULL,
  `emp_number` INT NULL,
  `added_by` INT NULL,
  `event_type_id` INT NULL,
  `currency_id` VARCHAR(3) NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Claim  entity: ClaimExpense
CREATE TABLE `ohrm_expense` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `date` DATETIME NULL,
  `amount` DECIMAL(12,2) NULL,
  `note` VARCHAR(1000) NULL,
  `is_deleted` TINYINT(1) NOT NULL DEFAULT 0,
  `expense_type_id` INT NULL,
  `request_id` INT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Claim  entity: ExpenseType
CREATE TABLE `ohrm_expense_type` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `name` VARCHAR(100) NOT NULL,
  `description` VARCHAR(1000) NULL,
  `status` TINYINT(1) NULL,
  `is_deleted` TINYINT(1) NOT NULL DEFAULT 0,
  `added_by` INT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Core  entity: Config
CREATE TABLE `hs_hr_config` (
  `name` VARCHAR(100) NOT NULL DEFAULT '',
  `value` LONGTEXT NOT NULL,
  PRIMARY KEY (`name`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Core  entity: UniqueId
CREATE TABLE `hs_hr_unique_id` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `last_id` INT UNSIGNED NOT NULL,
  `table_name` VARCHAR(50) NOT NULL,
  `field_name` VARCHAR(50) NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Core  entity: ApiPermission
CREATE TABLE `ohrm_api_permission` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `api_name` VARCHAR(255) NOT NULL,
  `module_id` INT NULL,
  `data_group_id` INT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `api_name` (`api_name`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Core  entity: CompositeDisplayField
CREATE TABLE `ohrm_composite_display_field` (
  `composite_display_field_id` BIGINT NOT NULL AUTO_INCREMENT,
  PRIMARY KEY (`composite_display_field_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Core  entity: DataGroup
CREATE TABLE `ohrm_data_group` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `name` VARCHAR(255) NOT NULL,
  `description` VARCHAR(255) NULL,
  `can_read` TINYINT(1) NULL,
  `can_create` TINYINT(1) NULL,
  `can_update` TINYINT(1) NULL,
  `can_delete` TINYINT(1) NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Core  entity: DisplayField
CREATE TABLE `ohrm_display_field` (
  `display_field_id` BIGINT NOT NULL AUTO_INCREMENT,
  `class_name` VARCHAR(255) NULL,
  PRIMARY KEY (`display_field_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Core  entity: DisplayFieldGroup
CREATE TABLE `ohrm_display_field_group` (
  `id` INT UNSIGNED NOT NULL AUTO_INCREMENT,
  `name` VARCHAR(255) NOT NULL,
  `is_list` TINYINT(1) NOT NULL DEFAULT 0,
  `report_group_id` BIGINT NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Core  entity: Email
CREATE TABLE `ohrm_email` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `name` VARCHAR(100) NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Core  entity: EmailProcessor
CREATE TABLE `ohrm_email_processor` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `class_name` VARCHAR(100) NULL,
  `email_id` INT NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Core  entity: EmailTemplate
CREATE TABLE `ohrm_email_template` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `locale` VARCHAR(20) NULL,
  `performer_role` VARCHAR(50) NULL,
  `recipient_role` VARCHAR(50) NULL,
  `subject` VARCHAR(255) NULL,
  `body` LONGTEXT NULL,
  `email_id` INT NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Core  entity: FilterField
CREATE TABLE `ohrm_filter_field` (
  `filter_field_id` BIGINT NOT NULL AUTO_INCREMENT,
  `name` VARCHAR(255) NOT NULL,
  `where_clause_part` LONGTEXT NOT NULL,
  `filter_field_widget` VARCHAR(255) NULL,
  `condition_no` INT NOT NULL,
  `required` VARCHAR(10) NULL,
  `class_name` VARCHAR(255) NULL,
  `report_group_id` BIGINT NOT NULL,
  PRIMARY KEY (`filter_field_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Core  entity: GroupField
CREATE TABLE `ohrm_group_field` (
  `group_field_id` BIGINT NOT NULL AUTO_INCREMENT,
  `name` VARCHAR(255) NOT NULL,
  `group_by_clause` LONGTEXT NOT NULL,
  `group_field_widget` VARCHAR(255) NULL,
  PRIMARY KEY (`group_field_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Core  entity: HomePage
CREATE TABLE `ohrm_home_page` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `action` VARCHAR(255) NULL,
  `enable_class` VARCHAR(100) NULL,
  `priority` INT NOT NULL DEFAULT 0,
  `user_role_id` INT NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Core  entity: Mail
CREATE TABLE `ohrm_mail_queue` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `to_list` LONGTEXT NOT NULL,
  `cc_list` LONGTEXT NULL,
  `bcc_list` LONGTEXT NULL,
  `subject` VARCHAR(1000) NULL,
  `body` LONGTEXT NOT NULL,
  `created_at` DATETIME NOT NULL,
  `sent_at` DATETIME NULL,
  `status` VARCHAR(12) NULL,
  `content_type` VARCHAR(20) NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Core  entity: MenuItem
CREATE TABLE `ohrm_menu_item` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `menu_title` VARCHAR(255) NOT NULL,
  `level` INT NOT NULL,
  `order_hint` INT NOT NULL,
  `status` TINYINT(1) NOT NULL DEFAULT 1,
  `additional_params` LONGTEXT NULL,
  `parent_id` INT NULL,
  `screen_id` INT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Core  entity: Module
CREATE TABLE `ohrm_module` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `name` VARCHAR(120) NULL,
  `display_name` VARCHAR(120) NOT NULL,
  `status` TINYINT(1) NULL DEFAULT 1,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Core  entity: ModuleDefaultPage
CREATE TABLE `ohrm_module_default_page` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `action` VARCHAR(255) NULL,
  `enable_class` VARCHAR(100) NULL,
  `priority` INT NOT NULL DEFAULT 0,
  `user_role_id` INT NOT NULL,
  `module_id` INT NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Core  entity: RegistrationEventQueue
CREATE TABLE `ohrm_registration_event_queue` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `event_type` INT NOT NULL,
  `published` TINYINT(1) NOT NULL DEFAULT 0,
  `event_time` DATETIME NULL,
  `publish_time` DATETIME NULL,
  `data` LONGTEXT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Core  entity: Report
CREATE TABLE `ohrm_report` (
  `report_id` BIGINT NOT NULL AUTO_INCREMENT,
  `name` VARCHAR(255) NOT NULL,
  `use_filter_field` TINYINT(1) NOT NULL,
  `type` VARCHAR(255) NULL,
  `report_group_id` BIGINT NOT NULL,
  PRIMARY KEY (`report_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Core  entity: ReportGroup
CREATE TABLE `ohrm_report_group` (
  `report_group_id` BIGINT NOT NULL AUTO_INCREMENT,
  `name` VARCHAR(255) NOT NULL,
  `core_sql` LONGTEXT NOT NULL,
  PRIMARY KEY (`report_group_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Core  entity: Screen
CREATE TABLE `ohrm_screen` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `name` VARCHAR(100) NOT NULL,
  `action_url` VARCHAR(255) NOT NULL,
  `menu_configurator` VARCHAR(255) NULL,
  `module_id` INT NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Core  entity: SelectedCompositeDisplayField
CREATE TABLE `ohrm_selected_composite_display_field` (
  `id` BIGINT NOT NULL,
  `composite_display_field_id` BIGINT NOT NULL,
  `report_id` BIGINT NOT NULL,
  PRIMARY KEY (`id`, `composite_display_field_id`, `report_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Core  entity: SelectedDisplayField
CREATE TABLE `ohrm_selected_display_field` (
  `id` BIGINT NOT NULL,
  `display_field_id` BIGINT NOT NULL,
  `report_id` BIGINT NOT NULL,
  PRIMARY KEY (`id`, `display_field_id`, `report_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Core  entity: SelectedDisplayFieldGroup
CREATE TABLE `ohrm_selected_display_field_group` (
  `id` INT UNSIGNED NOT NULL AUTO_INCREMENT,
  `report_id` BIGINT NOT NULL,
  `display_field_group_id` INT UNSIGNED NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Core  entity: SelectedFilterField
CREATE TABLE `ohrm_selected_filter_field` (
  `filter_field_order` BIGINT NOT NULL,
  `value1` VARCHAR(255) NULL,
  `value2` VARCHAR(255) NULL,
  `where_condition` VARCHAR(255) NULL,
  `type` VARCHAR(255) NOT NULL,
  `report_id` BIGINT NOT NULL,
  `filter_field_id` BIGINT NOT NULL,
  PRIMARY KEY (`report_id`, `filter_field_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Core  entity: SelectedGroupField
CREATE TABLE `ohrm_selected_group_field` (
  `group_field_id` BIGINT NOT NULL,
  `summary_display_field_id` BIGINT NOT NULL,
  `report_id` BIGINT NOT NULL,
  PRIMARY KEY (`group_field_id`, `summary_display_field_id`, `report_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Core  entity: SummaryDisplayField
CREATE TABLE `ohrm_summary_display_field` (
  `summary_display_field_id` BIGINT NOT NULL AUTO_INCREMENT,
  `function` VARCHAR(1000) NOT NULL,
  `label` VARCHAR(255) NOT NULL,
  `field_alias` VARCHAR(255) NULL,
  `is_sortable` VARCHAR(10) NOT NULL,
  `sort_order` VARCHAR(255) NULL,
  `sort_field` VARCHAR(255) NULL,
  `element_type` VARCHAR(255) NOT NULL,
  `element_property` VARCHAR(1000) NOT NULL,
  `width` VARCHAR(255) NOT NULL,
  `is_exportable` VARCHAR(10) NULL,
  `text_alignment_style` VARCHAR(20) NULL,
  `is_value_list` TINYINT(1) NOT NULL DEFAULT 0,
  `default_value` VARCHAR(255) NULL,
  `display_field_group_id` INT UNSIGNED NULL,
  PRIMARY KEY (`summary_display_field_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Core  entity: TaskSchedulerLog
CREATE TABLE `ohrm_task_scheduler_log` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `started_at` DATETIME NOT NULL,
  `finished_at` DATETIME NULL,
  `command` VARCHAR(255) NOT NULL,
  `input` LONGTEXT NULL,
  `status` INT NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Core  entity: User
CREATE TABLE `ohrm_user` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `user_name` VARCHAR(40) NULL,
  `user_password` VARCHAR(255) NULL,
  `deleted` TINYINT(1) NOT NULL DEFAULT 0,
  `status` TINYINT(1) NOT NULL DEFAULT 1,
  `date_entered` DATETIME NULL,
  `date_modified` DATETIME NULL,
  `modified_user_id` INT NULL,
  `created_by` INT NULL,
  `emp_number` INT NULL,
  `user_role_id` INT NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Core  entity: UserRole
CREATE TABLE `ohrm_user_role` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `name` VARCHAR(255) NOT NULL,
  `display_name` VARCHAR(255) NOT NULL,
  `is_assignable` TINYINT(1) NULL DEFAULT 0,
  `is_predefined` TINYINT(1) NULL DEFAULT 0,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Core  entity: DataGroupPermission
CREATE TABLE `ohrm_user_role_data_group` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `can_read` TINYINT(1) NULL,
  `can_create` TINYINT(1) NULL,
  `can_update` TINYINT(1) NULL,
  `can_delete` TINYINT(1) NULL,
  `self` TINYINT(1) NULL,
  `data_group_id` INT NULL,
  `user_role_id` INT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Core  entity: ScreenPermission
CREATE TABLE `ohrm_user_role_screen` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `can_read` TINYINT(1) NOT NULL DEFAULT 0,
  `can_create` TINYINT(1) NOT NULL DEFAULT 0,
  `can_update` TINYINT(1) NOT NULL DEFAULT 0,
  `can_delete` TINYINT(1) NOT NULL DEFAULT 0,
  `user_role_id` INT NOT NULL,
  `screen_id` INT NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Core  entity: WorkflowStateMachine
CREATE TABLE `ohrm_workflow_state_machine` (
  `id` BIGINT NOT NULL AUTO_INCREMENT,
  `workflow` VARCHAR(255) NOT NULL,
  `state` VARCHAR(255) NOT NULL,
  `role` VARCHAR(255) NOT NULL,
  `action` VARCHAR(255) NOT NULL,
  `resulting_state` VARCHAR(255) NOT NULL,
  `roles_to_notify` LONGTEXT NULL,
  `priority` INT NOT NULL DEFAULT 0,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: CoreOAuth  entity: OAuthAccessToken
CREATE TABLE `ohrm_oauth2_access_token` (
  `id` BIGINT NOT NULL AUTO_INCREMENT,
  `access_token` VARCHAR(255) NOT NULL,
  `client_id` BIGINT NOT NULL,
  `user_id` INT NOT NULL,
  `expiry_date_time_utc` DATETIME NOT NULL,
  `revoked` TINYINT(1) NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: CoreOAuth  entity: OAuthAuthorizationCode
CREATE TABLE `ohrm_oauth2_authorization_code` (
  `id` BIGINT NOT NULL AUTO_INCREMENT,
  `authorization_code` VARCHAR(255) NOT NULL,
  `client_id` BIGINT NOT NULL,
  `user_id` INT NOT NULL,
  `redirect_uri` VARCHAR(2000) NOT NULL,
  `expiry_date_time_utc` DATETIME NOT NULL,
  `revoked` TINYINT(1) NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: CoreOAuth  entity: OAuthClient
CREATE TABLE `ohrm_oauth2_client` (
  `id` BIGINT NOT NULL AUTO_INCREMENT,
  `name` VARCHAR(255) NOT NULL,
  `client_id` VARCHAR(255) NOT NULL,
  `client_secret` VARCHAR(255) NULL,
  `redirect_uri` VARCHAR(2000) NOT NULL,
  `is_confidential` TINYINT(1) NOT NULL,
  `enabled` TINYINT(1) NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: CoreOAuth  entity: OAuthRefreshToken
CREATE TABLE `ohrm_oauth2_refresh_token` (
  `id` BIGINT NOT NULL AUTO_INCREMENT,
  `refresh_token` VARCHAR(255) NOT NULL,
  `access_token` VARCHAR(255) NOT NULL,
  `expiry_date_time_utc` DATETIME NOT NULL,
  `revoked` TINYINT(1) NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: CorporateBranding  entity: Theme
CREATE TABLE `ohrm_theme` (
  `theme_id` INT NOT NULL AUTO_INCREMENT,
  `theme_name` VARCHAR(100) NULL,
  `variables` LONGTEXT NULL,
  `client_logo` LONGBLOB NULL,
  `client_logo_filename` VARCHAR(100) NULL,
  `client_logo_file_type` VARCHAR(100) NULL,
  `client_logo_file_size` INT NULL,
  `client_banner` LONGBLOB NULL,
  `client_banner_filename` VARCHAR(100) NULL,
  `client_banner_file_type` VARCHAR(100) NULL,
  `client_banner_file_size` INT NULL,
  `login_banner` LONGBLOB NULL,
  `login_banner_filename` VARCHAR(100) NULL,
  `login_banner_file_type` VARCHAR(100) NULL,
  `login_banner_file_size` INT NULL,
  `show_social_media_icons` TINYINT(1) NOT NULL DEFAULT 1,
  PRIMARY KEY (`theme_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: I18N  entity: I18NError
CREATE TABLE `ohrm_i18n_error` (
  `name` VARCHAR(255) NOT NULL,
  `message` VARCHAR(255) NOT NULL,
  PRIMARY KEY (`name`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: I18N  entity: I18NGroup
CREATE TABLE `ohrm_i18n_group` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `name` VARCHAR(255) NOT NULL,
  `title` VARCHAR(255) NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: I18N  entity: I18NImportError
CREATE TABLE `ohrm_i18n_import_error` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `lang_string_id` INT NOT NULL,
  `language_id` INT NOT NULL,
  `error_name` VARCHAR(255) NOT NULL,
  `imported_by` INT NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: I18N  entity: I18NLangString
CREATE TABLE `ohrm_i18n_lang_string` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `unit_id` VARCHAR(255) NOT NULL,
  `value` LONGTEXT NOT NULL,
  `note` LONGTEXT NULL,
  `version` VARCHAR(20) NULL,
  `group_id` INT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_ohrm_i18n_lang_string_value` (`value`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: I18N  entity: I18NLanguage
CREATE TABLE `ohrm_i18n_language` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `name` VARCHAR(255) NULL,
  `code` VARCHAR(100) NOT NULL,
  `enabled` TINYINT(1) NULL DEFAULT 1,
  `added` TINYINT(1) NULL DEFAULT 0,
  `modified_at` DATETIME NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_ohrm_i18n_language_code` (`code`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: I18N  entity: I18NTranslation
CREATE TABLE `ohrm_i18n_translate` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `value` LONGTEXT NULL,
  `customized` TINYINT(1) NOT NULL DEFAULT 0,
  `modified_at` DATETIME NULL,
  `lang_string_id` INT NULL,
  `language_id` INT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `translateUniqueId` (`lang_string_id`, `language_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: LDAPAuthentication  entity: LDAPSyncStatus
CREATE TABLE `ohrm_ldap_sync_status` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `sync_started_at` DATETIME NOT NULL,
  `sync_finished_at` DATETIME NULL,
  `sync_status` INT NOT NULL,
  `synced_by` INT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Leave  entity: Holiday
CREATE TABLE `ohrm_holiday` (
  `id` INT UNSIGNED NOT NULL AUTO_INCREMENT,
  `recurring` TINYINT(1) NULL DEFAULT 0,
  `description` LONGTEXT NULL,
  `date` DATE NULL,
  `length` INT UNSIGNED NULL,
  `operational_country_id` INT UNSIGNED NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Leave  entity: Leave
CREATE TABLE `ohrm_leave` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `date` DATE NULL,
  `length_hours` DECIMAL(6,2) NULL,
  `length_days` DECIMAL(6,4) NULL,
  `status` SMALLINT NULL,
  `start_time` TIME NULL,
  `end_time` TIME NULL,
  `duration_type` INT NOT NULL DEFAULT 0,
  `leave_request_id` INT UNSIGNED NOT NULL,
  `leave_type_id` INT UNSIGNED NOT NULL,
  `emp_number` INT NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Leave  entity: LeaveComment
CREATE TABLE `ohrm_leave_comment` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `created` DATETIME NULL,
  `comments` VARCHAR(255) NULL,
  `leave_id` INT NOT NULL,
  `created_by_id` INT NULL,
  `created_by_emp_number` INT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Leave  entity: LeaveEntitlement
CREATE TABLE `ohrm_leave_entitlement` (
  `id` INT UNSIGNED NOT NULL AUTO_INCREMENT,
  `no_of_days` DECIMAL(19,15) NOT NULL,
  `days_used` DECIMAL(8,4) NOT NULL DEFAULT 0.0,
  `from_date` DATETIME NOT NULL,
  `to_date` DATETIME NULL,
  `credited_date` DATETIME NULL,
  `note` VARCHAR(255) NULL,
  `deleted` TINYINT(1) NOT NULL DEFAULT 0,
  `emp_number` INT NOT NULL,
  `leave_type_id` INT UNSIGNED NOT NULL,
  `entitlement_type` INT UNSIGNED NOT NULL,
  `created_by_id` INT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Leave  entity: LeaveEntitlementType
CREATE TABLE `ohrm_leave_entitlement_type` (
  `id` INT UNSIGNED NOT NULL AUTO_INCREMENT,
  `name` VARCHAR(50) NOT NULL,
  `is_editable` TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Leave  entity: LeaveLeaveEntitlement
CREATE TABLE `ohrm_leave_leave_entitlement` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `length_days` DECIMAL(6,4) NULL,
  `leave_id` INT NOT NULL,
  `entitlement_id` INT UNSIGNED NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Leave  entity: LeavePeriodHistory
CREATE TABLE `ohrm_leave_period_history` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `leave_period_start_month` INT NOT NULL,
  `leave_period_start_day` INT NOT NULL,
  `created_at` DATE NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Leave  entity: LeaveRequest
CREATE TABLE `ohrm_leave_request` (
  `id` INT UNSIGNED NOT NULL AUTO_INCREMENT,
  `date_applied` DATE NOT NULL,
  `leave_type_id` INT UNSIGNED NOT NULL,
  `emp_number` INT NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Leave  entity: LeaveRequestComment
CREATE TABLE `ohrm_leave_request_comment` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `created` DATETIME NULL,
  `comments` VARCHAR(255) NULL,
  `leave_request_id` INT UNSIGNED NOT NULL,
  `created_by_id` INT NULL,
  `created_by_emp_number` INT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Leave  entity: LeaveStatus
CREATE TABLE `ohrm_leave_status` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `status` SMALLINT NOT NULL,
  `name` VARCHAR(100) NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Leave  entity: LeaveType
CREATE TABLE `ohrm_leave_type` (
  `id` INT UNSIGNED NOT NULL AUTO_INCREMENT,
  `name` VARCHAR(50) NOT NULL,
  `exclude_in_reports_if_no_entitlement` TINYINT(1) NOT NULL DEFAULT 0,
  `deleted` TINYINT(1) NOT NULL DEFAULT 0,
  `operational_country_id` INT UNSIGNED NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Leave  entity: WorkWeek
CREATE TABLE `ohrm_work_week` (
  `id` INT UNSIGNED NOT NULL AUTO_INCREMENT,
  `mon` INT UNSIGNED NOT NULL DEFAULT 0,
  `tue` INT UNSIGNED NOT NULL DEFAULT 0,
  `wed` INT UNSIGNED NOT NULL DEFAULT 0,
  `thu` INT UNSIGNED NOT NULL DEFAULT 0,
  `fri` INT UNSIGNED NOT NULL DEFAULT 0,
  `sat` INT UNSIGNED NOT NULL DEFAULT 0,
  `sun` INT UNSIGNED NOT NULL DEFAULT 0,
  `operational_country_id` INT UNSIGNED NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: OpenidAuthentication  entity: AuthProviderExtraDetails
CREATE TABLE `ohrm_auth_provider_extra_details` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `client_id` LONGTEXT NOT NULL,
  `client_secret` VARCHAR(512) NULL,
  `provider_id` INT NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: OpenidAuthentication  entity: OpenIdProvider
CREATE TABLE `ohrm_openid_provider` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `provider_name` VARCHAR(40) NULL,
  `provider_url` VARCHAR(2000) NULL,
  `status` TINYINT(1) NOT NULL DEFAULT 1,
  `require_verified_email` TINYINT(1) NOT NULL DEFAULT 0,
  `require_matching_subject` TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: OpenidAuthentication  entity: OpenIdUserIdentity
CREATE TABLE `ohrm_openid_user_identity` (
  `user_identity` VARCHAR(255) NULL,
  `user_id` INT NOT NULL,
  `provider_id` INT NOT NULL,
  PRIMARY KEY (`user_id`, `provider_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Performance  entity: Kpi
CREATE TABLE `ohrm_kpi` (
  `id` BIGINT NOT NULL AUTO_INCREMENT,
  `kpi_indicators` VARCHAR(255) NULL,
  `min_rating` INT NULL DEFAULT 0,
  `max_rating` INT NULL DEFAULT 0,
  `default_kpi` TINYINT(1) NULL,
  `deleted_at` DATETIME NULL,
  `job_title_code` INT NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Performance  entity: PerformanceReview
CREATE TABLE `ohrm_performance_review` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `status_id` INT NULL,
  `work_period_start` DATE NULL,
  `work_period_end` DATE NULL,
  `due_date` DATE NULL,
  `completed_date` DATE NULL,
  `activated_date` DATETIME NULL,
  `final_comment` LONGTEXT NULL,
  `final_rate` DECIMAL(18,2) NULL,
  `job_title_code` INT NULL,
  `department_id` INT NULL,
  `employee_number` INT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Performance  entity: PerformanceTracker
CREATE TABLE `ohrm_performance_track` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `tracker_name` VARCHAR(200) NOT NULL,
  `added_date` DATETIME NULL,
  `modified_date` DATETIME NULL,
  `status` INT NULL,
  `emp_number` INT NOT NULL,
  `added_by` INT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Performance  entity: PerformanceTrackerLog
CREATE TABLE `ohrm_performance_tracker_log` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `log` VARCHAR(150) NULL,
  `comment` VARCHAR(3000) NULL,
  `status` INT NULL,
  `achievement` VARCHAR(45) NULL,
  `added_date` DATETIME NULL,
  `modified_date` DATETIME NULL,
  `performance_track_id` INT NULL,
  `reviewer_id` INT NULL,
  `user_id` INT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Performance  entity: PerformanceTrackerReviewer
CREATE TABLE `ohrm_performance_tracker_reviewer` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `added_date` DATETIME NULL,
  `status` INT NULL,
  `performance_track_id` INT NOT NULL,
  `reviewer_id` INT NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Performance  entity: Reviewer
CREATE TABLE `ohrm_reviewer` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `status` INT NULL,
  `completed_date` DATETIME NULL,
  `comment` LONGTEXT NULL,
  `reviewer_group_id` INT NULL,
  `review_id` INT NULL,
  `employee_number` INT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Performance  entity: ReviewerGroup
CREATE TABLE `ohrm_reviewer_group` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `name` VARCHAR(50) NULL,
  `piority` INT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Performance  entity: ReviewerRating
CREATE TABLE `ohrm_reviewer_rating` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `rating` DECIMAL(18,2) NULL,
  `comment` LONGTEXT NULL,
  `review_id` INT NULL,
  `reviewer_id` INT NOT NULL,
  `kpi_id` BIGINT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Pim  entity: CustomField
CREATE TABLE `hs_hr_custom_fields` (
  `field_num` INT NOT NULL AUTO_INCREMENT,
  `name` VARCHAR(250) NOT NULL,
  `type` INT NOT NULL,
  `screen` VARCHAR(100) NULL,
  `extra_data` VARCHAR(250) NULL,
  PRIMARY KEY (`field_num`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Pim  entity: EmployeeAttachment
CREATE TABLE `hs_hr_emp_attachment` (
  `eattach_id` INT NOT NULL DEFAULT 0,
  `eattach_desc` VARCHAR(200) NULL,
  `eattach_filename` VARCHAR(100) NULL,
  `eattach_size` INT NULL DEFAULT 0,
  `eattach_attachment` LONGBLOB NULL,
  `eattach_type` VARCHAR(200) NULL,
  `screen` VARCHAR(100) NULL DEFAULT '',
  `attached_by` INT NULL,
  `attached_by_name` VARCHAR(200) NULL,
  `attached_time` DATETIME NULL DEFAULT CURRENT_TIMESTAMP,
  `emp_number` INT NOT NULL,
  PRIMARY KEY (`emp_number`, `eattach_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Pim  entity: EmployeeSalary
CREATE TABLE `hs_hr_emp_basicsalary` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `ebsal_basic_salary` VARCHAR(512) NULL,
  `salary_component` VARCHAR(100) NULL,
  `comments` VARCHAR(255) NULL,
  `emp_number` INT NOT NULL,
  `sal_grd_code` INT NULL,
  `currency_id` VARCHAR(3) NOT NULL,
  `payperiod_code` VARCHAR(13) NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Pim  entity: EmpContract
CREATE TABLE `hs_hr_emp_contract_extend` (
  `econ_extend_id` DECIMAL(10,0) NOT NULL DEFAULT 0.0,
  `econ_extend_start_date` DATETIME NULL,
  `econ_extend_end_date` DATETIME NULL,
  `emp_number` INT NOT NULL,
  PRIMARY KEY (`emp_number`, `econ_extend_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Pim  entity: EmpDependent
CREATE TABLE `hs_hr_emp_dependents` (
  `ed_seqno` DECIMAL(2,0) NOT NULL DEFAULT 0.0,
  `ed_name` VARCHAR(100) NULL DEFAULT '',
  `ed_relationship_type` VARCHAR(255) NULL,
  `ed_relationship` VARCHAR(100) NULL DEFAULT '',
  `ed_date_of_birth` DATE NULL,
  `emp_number` INT NOT NULL,
  PRIMARY KEY (`emp_number`, `ed_seqno`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Pim  entity: EmpDirectDebit
CREATE TABLE `hs_hr_emp_directdebit` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `dd_routing_num` INT NOT NULL,
  `dd_account` VARCHAR(100) NOT NULL DEFAULT '',
  `dd_amount` DECIMAL(11,2) NOT NULL,
  `dd_account_type` VARCHAR(20) NOT NULL DEFAULT '',
  `dd_transaction_type` VARCHAR(20) NOT NULL DEFAULT '',
  `salary_id` INT NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Pim  entity: EmpEmergencyContact
CREATE TABLE `hs_hr_emp_emergency_contacts` (
  `eec_seqno` DECIMAL(2,0) NOT NULL DEFAULT 0.0,
  `eec_name` VARCHAR(100) NULL DEFAULT '',
  `eec_relationship` VARCHAR(100) NULL DEFAULT '',
  `eec_home_no` VARCHAR(100) NULL DEFAULT '',
  `eec_mobile_no` VARCHAR(100) NULL DEFAULT '',
  `eec_office_no` VARCHAR(100) NULL DEFAULT '',
  `emp_number` INT NOT NULL,
  PRIMARY KEY (`emp_number`, `eec_seqno`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Pim  entity: EmployeeLanguage
CREATE TABLE `hs_hr_emp_language` (
  `fluency` SMALLINT NOT NULL DEFAULT 0,
  `competency` SMALLINT NULL DEFAULT 0,
  `comments` VARCHAR(100) NULL,
  `emp_number` INT NOT NULL,
  `lang_id` INT NOT NULL,
  PRIMARY KEY (`emp_number`, `lang_id`, `fluency`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Pim  entity: EmpLocations
CREATE TABLE `hs_hr_emp_locations` (
  `emp_number` INT NOT NULL,
  `location_id` INT NOT NULL,
  PRIMARY KEY (`emp_number`, `location_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Pim  entity: EmployeeMembership
CREATE TABLE `hs_hr_emp_member_detail` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `ememb_subscript_amount` DECIMAL(15,2) NULL,
  `ememb_subscript_ownership` VARCHAR(20) NULL,
  `ememb_subs_currency` VARCHAR(20) NULL,
  `ememb_commence_date` DATE NULL,
  `ememb_renewal_date` DATE NULL,
  `emp_number` INT NOT NULL,
  `membship_code` INT NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Pim  entity: EmployeeImmigrationRecord
CREATE TABLE `hs_hr_emp_passport` (
  `ep_seqno` DECIMAL(2,0) NOT NULL DEFAULT 0.0,
  `ep_passport_num` VARCHAR(100) NOT NULL DEFAULT '',
  `ep_passportissueddate` DATETIME NULL,
  `ep_passportexpiredate` DATETIME NULL,
  `ep_comments` VARCHAR(255) NULL,
  `ep_passport_type_flg` SMALLINT NULL,
  `ep_i9_status` VARCHAR(100) NULL DEFAULT '',
  `ep_i9_review_date` DATE NULL,
  `cou_code` VARCHAR(6) NULL,
  `emp_number` INT NOT NULL,
  PRIMARY KEY (`emp_number`, `ep_seqno`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Pim  entity: EmpPicture
CREATE TABLE `hs_hr_emp_picture` (
  `epic_picture` LONGBLOB NULL,
  `epic_filename` VARCHAR(100) NULL,
  `epic_type` VARCHAR(50) NULL,
  `epic_file_size` VARCHAR(20) NULL,
  `epic_file_width` VARCHAR(20) NULL,
  `epic_file_height` VARCHAR(20) NULL,
  `emp_number` INT NOT NULL,
  PRIMARY KEY (`emp_number`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Pim  entity: ReportTo
CREATE TABLE `hs_hr_emp_reportto` (
  `erep_sup_emp_number` INT NOT NULL,
  `erep_sub_emp_number` INT NOT NULL,
  `erep_reporting_mode` INT NOT NULL,
  PRIMARY KEY (`erep_sup_emp_number`, `erep_sub_emp_number`, `erep_reporting_mode`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Pim  entity: EmployeeSkill
CREATE TABLE `hs_hr_emp_skill` (
  `years_of_exp` DECIMAL(2,0) NULL,
  `comments` VARCHAR(100) NOT NULL DEFAULT '',
  `emp_number` INT NOT NULL,
  `skill_id` INT NOT NULL,
  PRIMARY KEY (`emp_number`, `skill_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Pim  entity: EmpUsTaxExemption
CREATE TABLE `hs_hr_emp_us_tax` (
  `tax_federal_status` VARCHAR(13) NULL,
  `tax_federal_exceptions` INT NULL DEFAULT 0,
  `tax_state` VARCHAR(13) NULL,
  `tax_state_status` VARCHAR(13) NULL,
  `tax_state_exceptions` INT NULL DEFAULT 0,
  `tax_unemp_state` VARCHAR(13) NULL,
  `tax_work_state` VARCHAR(13) NULL,
  `emp_number` INT NOT NULL,
  PRIMARY KEY (`emp_number`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Pim  entity: EmpWorkExperience
CREATE TABLE `hs_hr_emp_work_experience` (
  `eexp_seqno` DECIMAL(10,0) NOT NULL DEFAULT 0.0,
  `eexp_employer` VARCHAR(100) NULL,
  `eexp_jobtit` VARCHAR(120) NULL,
  `eexp_from_date` DATETIME NULL,
  `eexp_to_date` DATETIME NULL,
  `eexp_comments` VARCHAR(200) NULL,
  `eexp_internal` INT NULL,
  `emp_number` INT NOT NULL,
  PRIMARY KEY (`emp_number`, `eexp_seqno`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Pim  entity: Employee
CREATE TABLE `hs_hr_employee` (
  `emp_number` INT NOT NULL AUTO_INCREMENT,
  `employee_id` VARCHAR(50) NULL,
  `emp_lastname` VARCHAR(100) NOT NULL DEFAULT '',
  `emp_firstname` VARCHAR(100) NOT NULL DEFAULT '',
  `emp_middle_name` VARCHAR(100) NOT NULL DEFAULT '',
  `emp_nick_name` VARCHAR(100) NULL DEFAULT '',
  `emp_smoker` SMALLINT NULL DEFAULT 0,
  `ethnic_race_code` VARCHAR(13) NULL,
  `emp_birthday` DATE NULL,
  `emp_gender` SMALLINT NULL,
  `emp_marital_status` VARCHAR(20) NULL,
  `emp_ssn_num` VARCHAR(512) NULL DEFAULT '',
  `emp_sin_num` VARCHAR(100) NULL DEFAULT '',
  `emp_other_id` VARCHAR(100) NULL DEFAULT '',
  `emp_dri_lice_num` VARCHAR(100) NULL DEFAULT '',
  `emp_dri_lice_exp_date` DATE NULL,
  `emp_military_service` VARCHAR(100) NULL DEFAULT '',
  `emp_street1` VARCHAR(100) NULL DEFAULT '',
  `emp_street2` VARCHAR(100) NULL DEFAULT '',
  `city_code` VARCHAR(100) NULL DEFAULT '',
  `coun_code` VARCHAR(100) NULL DEFAULT '',
  `provin_code` VARCHAR(100) NULL DEFAULT '',
  `emp_zipcode` VARCHAR(20) NULL,
  `emp_hm_telephone` VARCHAR(50) NULL,
  `emp_mobile` VARCHAR(50) NULL,
  `emp_work_telephone` VARCHAR(50) NULL,
  `emp_work_email` VARCHAR(50) NULL,
  `sal_grd_code` VARCHAR(13) NULL,
  `joined_date` DATE NULL,
  `emp_oth_email` VARCHAR(50) NULL,
  `custom1` VARCHAR(250) NULL,
  `custom2` VARCHAR(250) NULL,
  `custom3` VARCHAR(250) NULL,
  `custom4` VARCHAR(250) NULL,
  `custom5` VARCHAR(250) NULL,
  `custom6` VARCHAR(250) NULL,
  `custom7` VARCHAR(250) NULL,
  `custom8` VARCHAR(250) NULL,
  `custom9` VARCHAR(250) NULL,
  `custom10` VARCHAR(250) NULL,
  `purged_at` DATETIME NULL,
  `nation_code` INT NULL,
  `emp_status` INT NULL,
  `job_title_code` INT NULL,
  `eeo_cat_code` INT NULL,
  `work_station` INT NULL,
  `termination_id` INT NULL,
  PRIMARY KEY (`emp_number`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Pim  entity: PayPeriod
CREATE TABLE `hs_hr_payperiod` (
  `payperiod_code` VARCHAR(13) NOT NULL DEFAULT '',
  `payperiod_name` VARCHAR(100) NULL,
  PRIMARY KEY (`payperiod_code`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Pim  entity: EmployeeEducation
CREATE TABLE `ohrm_emp_education` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `institute` VARCHAR(100) NULL,
  `major` VARCHAR(100) NULL,
  `year` DECIMAL(4,0) NULL,
  `score` VARCHAR(25) NULL,
  `start_date` DATE NULL,
  `end_date` DATE NULL,
  `emp_number` INT NOT NULL,
  `education_id` INT NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Pim  entity: EmployeeLicense
CREATE TABLE `ohrm_emp_license` (
  `license_no` VARCHAR(50) NULL,
  `license_issued_date` DATE NULL,
  `license_expiry_date` DATE NULL,
  `license_id` INT NOT NULL,
  `emp_number` INT NOT NULL,
  PRIMARY KEY (`emp_number`, `license_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Pim  entity: ReportingMethod
CREATE TABLE `ohrm_emp_reporting_method` (
  `reporting_method_id` INT NOT NULL AUTO_INCREMENT,
  `reporting_method_name` VARCHAR(100) NOT NULL,
  PRIMARY KEY (`reporting_method_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Pim  entity: EmployeeTerminationRecord
CREATE TABLE `ohrm_emp_termination` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `termination_date` DATE NOT NULL,
  `note` VARCHAR(255) NULL,
  `reason_id` INT NULL,
  `emp_number` INT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Pim  entity: TerminationReason
CREATE TABLE `ohrm_emp_termination_reason` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `name` VARCHAR(100) NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Pim  entity: EmployeeEvent
CREATE TABLE `ohrm_employee_event` (
  `event_id` INT NOT NULL AUTO_INCREMENT,
  `employee_id` INT NOT NULL DEFAULT 0,
  `type` VARCHAR(45) NOT NULL,
  `event` VARCHAR(45) NOT NULL,
  `note` VARCHAR(150) NOT NULL,
  `created_date` DATETIME NOT NULL,
  `created_by` VARCHAR(45) NOT NULL,
  PRIMARY KEY (`event_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Pim  entity: EmployeeSubscription
CREATE TABLE `ohrm_employee_subscription` (
  `id` INT UNSIGNED NOT NULL AUTO_INCREMENT,
  `employee_id` INT NOT NULL,
  `status` INT NOT NULL,
  `created_at` DATETIME NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Pim  entity: EmployeeWorkShift
CREATE TABLE `ohrm_employee_work_shift` (
  `work_shift_id` INT NOT NULL,
  `emp_number` INT NOT NULL,
  PRIMARY KEY (`work_shift_id`, `emp_number`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Recruitment  entity: Candidate
CREATE TABLE `ohrm_job_candidate` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `first_name` VARCHAR(30) NOT NULL,
  `middle_name` VARCHAR(30) NULL,
  `last_name` VARCHAR(30) NOT NULL,
  `email` VARCHAR(100) NOT NULL,
  `contact_number` VARCHAR(30) NULL,
  `status` INT NOT NULL,
  `comment` LONGTEXT NULL,
  `mode_of_application` INT NOT NULL,
  `date_of_application` DATE NOT NULL,
  `cv_file_id` INT NULL,
  `cv_text_version` LONGTEXT NULL,
  `keywords` VARCHAR(255) NULL,
  `consent_to_keep_data` TINYINT(1) NOT NULL DEFAULT 0,
  `added_person` INT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Recruitment  entity: CandidateAttachment
CREATE TABLE `ohrm_job_candidate_attachment` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `file_name` VARCHAR(200) NOT NULL,
  `file_type` VARCHAR(200) NULL,
  `file_size` INT NOT NULL,
  `file_content` LONGBLOB NULL,
  `attachment_type` INT NULL,
  `candidate_id` INT NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Recruitment  entity: CandidateHistory
CREATE TABLE `ohrm_job_candidate_history` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `candidate_vacancy_name` VARCHAR(255) NULL,
  `action` INT NOT NULL,
  `performed_date` DATETIME NOT NULL,
  `note` LONGTEXT NULL,
  `interviewers` VARCHAR(255) NULL,
  `candidate_id` INT NOT NULL,
  `vacancy_id` INT NULL,
  `interview_id` INT NULL,
  `performed_by` INT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Recruitment  entity: CandidateVacancy
CREATE TABLE `ohrm_job_candidate_vacancy` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `status` VARCHAR(100) NOT NULL,
  `applied_date` DATE NOT NULL,
  `candidate_id` INT NOT NULL,
  `vacancy_id` INT NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Recruitment  entity: Interview
CREATE TABLE `ohrm_job_interview` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `interview_name` VARCHAR(100) NOT NULL,
  `interview_date` DATE NULL,
  `interview_time` TIME NULL,
  `note` LONGTEXT NULL,
  `candidate_vacancy_id` INT NULL,
  `candidate_id` INT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Recruitment  entity: InterviewAttachment
CREATE TABLE `ohrm_job_interview_attachment` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `file_name` VARCHAR(200) NOT NULL,
  `file_type` VARCHAR(200) NULL,
  `file_size` INT NOT NULL,
  `file_content` LONGBLOB NULL,
  `attachment_type` INT NULL,
  `comment` VARCHAR(255) NULL,
  `interview_id` INT NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Recruitment  entity: InterviewInterviewer
CREATE TABLE `ohrm_job_interview_interviewer` (
  `interview_id` INT NOT NULL,
  `interviewer_id` INT NOT NULL,
  PRIMARY KEY (`interview_id`, `interviewer_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Recruitment  entity: Vacancy
CREATE TABLE `ohrm_job_vacancy` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `name` VARCHAR(100) NOT NULL,
  `description` LONGTEXT NULL,
  `no_of_positions` INT NULL,
  `status` TINYINT(1) NOT NULL DEFAULT 1,
  `published_in_feed` TINYINT(1) NOT NULL DEFAULT 0,
  `defined_time` DATETIME NOT NULL,
  `updated_time` DATETIME NOT NULL,
  `job_title_code` INT NOT NULL,
  `hiring_manager_id` INT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Recruitment  entity: VacancyAttachment
CREATE TABLE `ohrm_job_vacancy_attachment` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `file_name` VARCHAR(200) NOT NULL,
  `file_type` VARCHAR(200) NULL,
  `file_size` INT NOT NULL,
  `file_content` LONGBLOB NULL,
  `attachment_type` INT NULL,
  `comment` VARCHAR(255) NULL,
  `vacancy_id` INT NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Time  entity: Customer
CREATE TABLE `ohrm_customer` (
  `customer_id` INT NOT NULL AUTO_INCREMENT,
  `is_deleted` TINYINT(1) NULL DEFAULT 0,
  `name` VARCHAR(100) NOT NULL,
  `description` VARCHAR(255) NULL,
  PRIMARY KEY (`customer_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Time  entity: Project
CREATE TABLE `ohrm_project` (
  `project_id` INT NOT NULL AUTO_INCREMENT,
  `name` VARCHAR(100) NULL,
  `description` VARCHAR(256) NULL,
  `is_deleted` TINYINT(1) NULL DEFAULT 0,
  `customer_id` INT NOT NULL,
  PRIMARY KEY (`project_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Time  entity: ProjectActivity
CREATE TABLE `ohrm_project_activity` (
  `activity_id` INT NOT NULL AUTO_INCREMENT,
  `is_deleted` TINYINT(1) NULL DEFAULT 0,
  `name` VARCHAR(110) NULL,
  `project_id` INT NOT NULL,
  PRIMARY KEY (`activity_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Time  entity: ProjectAdmin
CREATE TABLE `ohrm_project_admin` (
  `project_id` INT NOT NULL,
  `emp_number` INT NOT NULL,
  PRIMARY KEY (`project_id`, `emp_number`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Time  entity: Timesheet
CREATE TABLE `ohrm_timesheet` (
  `timesheet_id` BIGINT NOT NULL AUTO_INCREMENT,
  `state` VARCHAR(255) NOT NULL,
  `start_date` DATE NOT NULL,
  `end_date` DATE NOT NULL,
  `employee_id` INT NOT NULL,
  PRIMARY KEY (`timesheet_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Time  entity: TimesheetActionLog
CREATE TABLE `ohrm_timesheet_action_log` (
  `timesheet_action_log_id` BIGINT NOT NULL AUTO_INCREMENT,
  `action` VARCHAR(255) NULL,
  `comment` VARCHAR(255) NULL,
  `date_time` DATE NOT NULL,
  `performed_by` INT NULL,
  `timesheet_id` BIGINT NOT NULL,
  PRIMARY KEY (`timesheet_action_log_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: Time  entity: TimesheetItem
CREATE TABLE `ohrm_timesheet_item` (
  `timesheet_item_id` BIGINT NOT NULL AUTO_INCREMENT,
  `date` DATE NOT NULL,
  `duration` BIGINT NULL,
  `comment` LONGTEXT NULL,
  `timesheet_id` BIGINT NOT NULL,
  `project_id` INT NOT NULL,
  `activity_id` INT NOT NULL,
  `employee_id` INT NOT NULL,
  PRIMARY KEY (`timesheet_item_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: WorkspaceNotifications  entity: WorkspaceNotificationLog
CREATE TABLE `ohrm_workspace_notification_log` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `event_type` VARCHAR(32) NOT NULL,
  `event_date` DATE NOT NULL,
  `status` VARCHAR(20) NOT NULL,
  `recipient_count` INT NOT NULL DEFAULT 0,
  `error_message` LONGTEXT NULL,
  `created_at` DATETIME NULL,
  `registration_id` INT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- plugin: WorkspaceNotifications  entity: WorkspaceNotificationRegistration
CREATE TABLE `ohrm_workspace_notification_registration` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `provider` VARCHAR(20) NOT NULL DEFAULT 'slack',
  `event_type` VARCHAR(32) NOT NULL,
  `webhook_url` LONGTEXT NOT NULL,
  `channel_label` VARCHAR(100) NULL,
  `timezone` VARCHAR(64) NOT NULL DEFAULT 'UTC',
  `daily_send_time` VARCHAR(5) NOT NULL DEFAULT '09:00',
  `is_active` TINYINT(1) NOT NULL DEFAULT 1,
  `created_at` DATETIME NULL,
  `updated_at` DATETIME NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- join table
CREATE TABLE `ohrm_workspace_notification_registration_subunit` (
  `registration_id` INT NOT NULL,
  `subunit_id` INT NOT NULL,
  PRIMARY KEY (`registration_id`, `subunit_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- foreign keys
ALTER TABLE `ohrm_email_subscriber` ADD CONSTRAINT `fk_ohrm_email_subscriber_notification_id` FOREIGN KEY (`notification_id`) REFERENCES `ohrm_email_notification` (`id`);
ALTER TABLE `ohrm_job_specification_attachment` ADD CONSTRAINT `fk_ohrm_job_specification_attachment_job_title_id` FOREIGN KEY (`job_title_id`) REFERENCES `ohrm_job_title` (`id`);
ALTER TABLE `ohrm_location` ADD CONSTRAINT `fk_ohrm_location_country_code` FOREIGN KEY (`country_code`) REFERENCES `hs_hr_country` (`cou_code`);
ALTER TABLE `ohrm_operational_country` ADD CONSTRAINT `fk_ohrm_operational_country_country_code` FOREIGN KEY (`country_code`) REFERENCES `hs_hr_country` (`cou_code`);
ALTER TABLE `ohrm_pay_grade_currency` ADD CONSTRAINT `fk_ohrm_pay_grade_currency_pay_grade_id` FOREIGN KEY (`pay_grade_id`) REFERENCES `ohrm_pay_grade` (`id`);
ALTER TABLE `ohrm_pay_grade_currency` ADD CONSTRAINT `fk_ohrm_pay_grade_currency_currency_id` FOREIGN KEY (`currency_id`) REFERENCES `hs_hr_currency_type` (`currency_id`);
ALTER TABLE `ohrm_attendance_record` ADD CONSTRAINT `fk_ohrm_attendance_record_employee_id` FOREIGN KEY (`employee_id`) REFERENCES `hs_hr_employee` (`emp_number`);
ALTER TABLE `ohrm_enforce_password` ADD CONSTRAINT `fk_ohrm_enforce_password_user_id` FOREIGN KEY (`user_id`) REFERENCES `ohrm_user` (`id`);
ALTER TABLE `ohrm_user_auth_provider` ADD CONSTRAINT `fk_ohrm_user_auth_provider_user_id` FOREIGN KEY (`user_id`) REFERENCES `ohrm_user` (`id`);
ALTER TABLE `ohrm_buzz_comment` ADD CONSTRAINT `fk_ohrm_buzz_comment_share_id` FOREIGN KEY (`share_id`) REFERENCES `ohrm_buzz_share` (`id`);
ALTER TABLE `ohrm_buzz_comment` ADD CONSTRAINT `fk_ohrm_buzz_comment_employee_number` FOREIGN KEY (`employee_number`) REFERENCES `hs_hr_employee` (`emp_number`);
ALTER TABLE `ohrm_buzz_like_on_comment` ADD CONSTRAINT `fk_ohrm_buzz_like_on_comment_comment_id` FOREIGN KEY (`comment_id`) REFERENCES `ohrm_buzz_comment` (`id`);
ALTER TABLE `ohrm_buzz_like_on_comment` ADD CONSTRAINT `fk_ohrm_buzz_like_on_comment_employee_number` FOREIGN KEY (`employee_number`) REFERENCES `hs_hr_employee` (`emp_number`);
ALTER TABLE `ohrm_buzz_like_on_share` ADD CONSTRAINT `fk_ohrm_buzz_like_on_share_share_id` FOREIGN KEY (`share_id`) REFERENCES `ohrm_buzz_share` (`id`);
ALTER TABLE `ohrm_buzz_like_on_share` ADD CONSTRAINT `fk_ohrm_buzz_like_on_share_employee_number` FOREIGN KEY (`employee_number`) REFERENCES `hs_hr_employee` (`emp_number`);
ALTER TABLE `ohrm_buzz_link` ADD CONSTRAINT `fk_ohrm_buzz_link_post_id` FOREIGN KEY (`post_id`) REFERENCES `ohrm_buzz_post` (`id`);
ALTER TABLE `ohrm_buzz_photo` ADD CONSTRAINT `fk_ohrm_buzz_photo_post_id` FOREIGN KEY (`post_id`) REFERENCES `ohrm_buzz_post` (`id`);
ALTER TABLE `ohrm_buzz_post` ADD CONSTRAINT `fk_ohrm_buzz_post_employee_number` FOREIGN KEY (`employee_number`) REFERENCES `hs_hr_employee` (`emp_number`);
ALTER TABLE `ohrm_buzz_share` ADD CONSTRAINT `fk_ohrm_buzz_share_post_id` FOREIGN KEY (`post_id`) REFERENCES `ohrm_buzz_post` (`id`);
ALTER TABLE `ohrm_buzz_share` ADD CONSTRAINT `fk_ohrm_buzz_share_employee_number` FOREIGN KEY (`employee_number`) REFERENCES `hs_hr_employee` (`emp_number`);
ALTER TABLE `ohrm_claim_attachment` ADD CONSTRAINT `fk_ohrm_claim_attachment_attached_by` FOREIGN KEY (`attached_by`) REFERENCES `ohrm_user` (`id`);
ALTER TABLE `ohrm_claim_event` ADD CONSTRAINT `fk_ohrm_claim_event_added_by` FOREIGN KEY (`added_by`) REFERENCES `ohrm_user` (`id`);
ALTER TABLE `ohrm_claim_request` ADD CONSTRAINT `fk_ohrm_claim_request_emp_number` FOREIGN KEY (`emp_number`) REFERENCES `hs_hr_employee` (`emp_number`);
ALTER TABLE `ohrm_claim_request` ADD CONSTRAINT `fk_ohrm_claim_request_added_by` FOREIGN KEY (`added_by`) REFERENCES `ohrm_user` (`id`);
ALTER TABLE `ohrm_claim_request` ADD CONSTRAINT `fk_ohrm_claim_request_event_type_id` FOREIGN KEY (`event_type_id`) REFERENCES `ohrm_claim_event` (`id`);
ALTER TABLE `ohrm_claim_request` ADD CONSTRAINT `fk_ohrm_claim_request_currency_id` FOREIGN KEY (`currency_id`) REFERENCES `hs_hr_currency_type` (`currency_id`);
ALTER TABLE `ohrm_expense` ADD CONSTRAINT `fk_ohrm_expense_expense_type_id` FOREIGN KEY (`expense_type_id`) REFERENCES `ohrm_expense_type` (`id`);
ALTER TABLE `ohrm_expense` ADD CONSTRAINT `fk_ohrm_expense_request_id` FOREIGN KEY (`request_id`) REFERENCES `ohrm_claim_request` (`id`);
ALTER TABLE `ohrm_expense_type` ADD CONSTRAINT `fk_ohrm_expense_type_added_by` FOREIGN KEY (`added_by`) REFERENCES `ohrm_user` (`id`);
ALTER TABLE `ohrm_api_permission` ADD CONSTRAINT `fk_ohrm_api_permission_module_id` FOREIGN KEY (`module_id`) REFERENCES `ohrm_module` (`id`);
ALTER TABLE `ohrm_api_permission` ADD CONSTRAINT `fk_ohrm_api_permission_data_group_id` FOREIGN KEY (`data_group_id`) REFERENCES `ohrm_data_group` (`id`);
ALTER TABLE `ohrm_display_field_group` ADD CONSTRAINT `fk_ohrm_display_field_group_report_group_id` FOREIGN KEY (`report_group_id`) REFERENCES `ohrm_report_group` (`report_group_id`);
ALTER TABLE `ohrm_email_processor` ADD CONSTRAINT `fk_ohrm_email_processor_email_id` FOREIGN KEY (`email_id`) REFERENCES `ohrm_email` (`id`);
ALTER TABLE `ohrm_email_template` ADD CONSTRAINT `fk_ohrm_email_template_email_id` FOREIGN KEY (`email_id`) REFERENCES `ohrm_email` (`id`);
ALTER TABLE `ohrm_filter_field` ADD CONSTRAINT `fk_ohrm_filter_field_report_group_id` FOREIGN KEY (`report_group_id`) REFERENCES `ohrm_report_group` (`report_group_id`);
ALTER TABLE `ohrm_home_page` ADD CONSTRAINT `fk_ohrm_home_page_user_role_id` FOREIGN KEY (`user_role_id`) REFERENCES `ohrm_user_role` (`id`);
ALTER TABLE `ohrm_menu_item` ADD CONSTRAINT `fk_ohrm_menu_item_parent_id` FOREIGN KEY (`parent_id`) REFERENCES `ohrm_menu_item` (`id`);
ALTER TABLE `ohrm_menu_item` ADD CONSTRAINT `fk_ohrm_menu_item_screen_id` FOREIGN KEY (`screen_id`) REFERENCES `ohrm_screen` (`id`);
ALTER TABLE `ohrm_module_default_page` ADD CONSTRAINT `fk_ohrm_module_default_page_user_role_id` FOREIGN KEY (`user_role_id`) REFERENCES `ohrm_user_role` (`id`);
ALTER TABLE `ohrm_module_default_page` ADD CONSTRAINT `fk_ohrm_module_default_page_module_id` FOREIGN KEY (`module_id`) REFERENCES `ohrm_module` (`id`);
ALTER TABLE `ohrm_report` ADD CONSTRAINT `fk_ohrm_report_report_group_id` FOREIGN KEY (`report_group_id`) REFERENCES `ohrm_report_group` (`report_group_id`);
ALTER TABLE `ohrm_screen` ADD CONSTRAINT `fk_ohrm_screen_module_id` FOREIGN KEY (`module_id`) REFERENCES `ohrm_module` (`id`);
ALTER TABLE `ohrm_selected_composite_display_field` ADD CONSTRAINT `fk_ohrm_selected_composite_display_field_composite_display_field` FOREIGN KEY (`composite_display_field_id`) REFERENCES `ohrm_composite_display_field` (`composite_display_field_id`);
ALTER TABLE `ohrm_selected_composite_display_field` ADD CONSTRAINT `fk_ohrm_selected_composite_display_field_report_id` FOREIGN KEY (`report_id`) REFERENCES `ohrm_report` (`report_id`);
ALTER TABLE `ohrm_selected_display_field` ADD CONSTRAINT `fk_ohrm_selected_display_field_display_field_id` FOREIGN KEY (`display_field_id`) REFERENCES `ohrm_display_field` (`display_field_id`);
ALTER TABLE `ohrm_selected_display_field` ADD CONSTRAINT `fk_ohrm_selected_display_field_report_id` FOREIGN KEY (`report_id`) REFERENCES `ohrm_report` (`report_id`);
ALTER TABLE `ohrm_selected_display_field_group` ADD CONSTRAINT `fk_ohrm_selected_display_field_group_report_id` FOREIGN KEY (`report_id`) REFERENCES `ohrm_report` (`report_id`);
ALTER TABLE `ohrm_selected_display_field_group` ADD CONSTRAINT `fk_ohrm_selected_display_field_group_display_field_group_id` FOREIGN KEY (`display_field_group_id`) REFERENCES `ohrm_display_field_group` (`id`);
ALTER TABLE `ohrm_selected_filter_field` ADD CONSTRAINT `fk_ohrm_selected_filter_field_report_id` FOREIGN KEY (`report_id`) REFERENCES `ohrm_report` (`report_id`);
ALTER TABLE `ohrm_selected_filter_field` ADD CONSTRAINT `fk_ohrm_selected_filter_field_filter_field_id` FOREIGN KEY (`filter_field_id`) REFERENCES `ohrm_filter_field` (`filter_field_id`);
ALTER TABLE `ohrm_selected_group_field` ADD CONSTRAINT `fk_ohrm_selected_group_field_group_field_id` FOREIGN KEY (`group_field_id`) REFERENCES `ohrm_group_field` (`group_field_id`);
ALTER TABLE `ohrm_selected_group_field` ADD CONSTRAINT `fk_ohrm_selected_group_field_summary_display_field_id` FOREIGN KEY (`summary_display_field_id`) REFERENCES `ohrm_summary_display_field` (`summary_display_field_id`);
ALTER TABLE `ohrm_selected_group_field` ADD CONSTRAINT `fk_ohrm_selected_group_field_report_id` FOREIGN KEY (`report_id`) REFERENCES `ohrm_report` (`report_id`);
ALTER TABLE `ohrm_summary_display_field` ADD CONSTRAINT `fk_ohrm_summary_display_field_display_field_group_id` FOREIGN KEY (`display_field_group_id`) REFERENCES `ohrm_display_field_group` (`id`);
ALTER TABLE `ohrm_user` ADD CONSTRAINT `fk_ohrm_user_emp_number` FOREIGN KEY (`emp_number`) REFERENCES `hs_hr_employee` (`emp_number`);
ALTER TABLE `ohrm_user` ADD CONSTRAINT `fk_ohrm_user_user_role_id` FOREIGN KEY (`user_role_id`) REFERENCES `ohrm_user_role` (`id`);
ALTER TABLE `ohrm_user_role_data_group` ADD CONSTRAINT `fk_ohrm_user_role_data_group_data_group_id` FOREIGN KEY (`data_group_id`) REFERENCES `ohrm_data_group` (`id`);
ALTER TABLE `ohrm_user_role_data_group` ADD CONSTRAINT `fk_ohrm_user_role_data_group_user_role_id` FOREIGN KEY (`user_role_id`) REFERENCES `ohrm_user_role` (`id`);
ALTER TABLE `ohrm_user_role_screen` ADD CONSTRAINT `fk_ohrm_user_role_screen_user_role_id` FOREIGN KEY (`user_role_id`) REFERENCES `ohrm_user_role` (`id`);
ALTER TABLE `ohrm_user_role_screen` ADD CONSTRAINT `fk_ohrm_user_role_screen_screen_id` FOREIGN KEY (`screen_id`) REFERENCES `ohrm_screen` (`id`);
ALTER TABLE `ohrm_i18n_import_error` ADD CONSTRAINT `fk_ohrm_i18n_import_error_lang_string_id` FOREIGN KEY (`lang_string_id`) REFERENCES `ohrm_i18n_lang_string` (`id`);
ALTER TABLE `ohrm_i18n_import_error` ADD CONSTRAINT `fk_ohrm_i18n_import_error_language_id` FOREIGN KEY (`language_id`) REFERENCES `ohrm_i18n_language` (`id`);
ALTER TABLE `ohrm_i18n_import_error` ADD CONSTRAINT `fk_ohrm_i18n_import_error_error_name` FOREIGN KEY (`error_name`) REFERENCES `ohrm_i18n_error` (`name`);
ALTER TABLE `ohrm_i18n_import_error` ADD CONSTRAINT `fk_ohrm_i18n_import_error_imported_by` FOREIGN KEY (`imported_by`) REFERENCES `hs_hr_employee` (`emp_number`);
ALTER TABLE `ohrm_i18n_lang_string` ADD CONSTRAINT `fk_ohrm_i18n_lang_string_group_id` FOREIGN KEY (`group_id`) REFERENCES `ohrm_i18n_group` (`id`);
ALTER TABLE `ohrm_i18n_translate` ADD CONSTRAINT `fk_ohrm_i18n_translate_lang_string_id` FOREIGN KEY (`lang_string_id`) REFERENCES `ohrm_i18n_lang_string` (`id`);
ALTER TABLE `ohrm_i18n_translate` ADD CONSTRAINT `fk_ohrm_i18n_translate_language_id` FOREIGN KEY (`language_id`) REFERENCES `ohrm_i18n_language` (`id`);
ALTER TABLE `ohrm_ldap_sync_status` ADD CONSTRAINT `fk_ohrm_ldap_sync_status_synced_by` FOREIGN KEY (`synced_by`) REFERENCES `ohrm_user` (`id`);
ALTER TABLE `ohrm_holiday` ADD CONSTRAINT `fk_ohrm_holiday_operational_country_id` FOREIGN KEY (`operational_country_id`) REFERENCES `ohrm_operational_country` (`id`);
ALTER TABLE `ohrm_leave` ADD CONSTRAINT `fk_ohrm_leave_leave_request_id` FOREIGN KEY (`leave_request_id`) REFERENCES `ohrm_leave_request` (`id`);
ALTER TABLE `ohrm_leave` ADD CONSTRAINT `fk_ohrm_leave_leave_type_id` FOREIGN KEY (`leave_type_id`) REFERENCES `ohrm_leave_type` (`id`);
ALTER TABLE `ohrm_leave` ADD CONSTRAINT `fk_ohrm_leave_emp_number` FOREIGN KEY (`emp_number`) REFERENCES `hs_hr_employee` (`emp_number`);
ALTER TABLE `ohrm_leave_comment` ADD CONSTRAINT `fk_ohrm_leave_comment_leave_id` FOREIGN KEY (`leave_id`) REFERENCES `ohrm_leave` (`id`);
ALTER TABLE `ohrm_leave_comment` ADD CONSTRAINT `fk_ohrm_leave_comment_created_by_id` FOREIGN KEY (`created_by_id`) REFERENCES `ohrm_user` (`id`);
ALTER TABLE `ohrm_leave_comment` ADD CONSTRAINT `fk_ohrm_leave_comment_created_by_emp_number` FOREIGN KEY (`created_by_emp_number`) REFERENCES `hs_hr_employee` (`emp_number`);
ALTER TABLE `ohrm_leave_entitlement` ADD CONSTRAINT `fk_ohrm_leave_entitlement_emp_number` FOREIGN KEY (`emp_number`) REFERENCES `hs_hr_employee` (`emp_number`);
ALTER TABLE `ohrm_leave_entitlement` ADD CONSTRAINT `fk_ohrm_leave_entitlement_leave_type_id` FOREIGN KEY (`leave_type_id`) REFERENCES `ohrm_leave_type` (`id`);
ALTER TABLE `ohrm_leave_entitlement` ADD CONSTRAINT `fk_ohrm_leave_entitlement_entitlement_type` FOREIGN KEY (`entitlement_type`) REFERENCES `ohrm_leave_entitlement_type` (`id`);
ALTER TABLE `ohrm_leave_entitlement` ADD CONSTRAINT `fk_ohrm_leave_entitlement_created_by_id` FOREIGN KEY (`created_by_id`) REFERENCES `ohrm_user` (`id`);
ALTER TABLE `ohrm_leave_leave_entitlement` ADD CONSTRAINT `fk_ohrm_leave_leave_entitlement_leave_id` FOREIGN KEY (`leave_id`) REFERENCES `ohrm_leave` (`id`);
ALTER TABLE `ohrm_leave_leave_entitlement` ADD CONSTRAINT `fk_ohrm_leave_leave_entitlement_entitlement_id` FOREIGN KEY (`entitlement_id`) REFERENCES `ohrm_leave_entitlement` (`id`);
ALTER TABLE `ohrm_leave_request` ADD CONSTRAINT `fk_ohrm_leave_request_leave_type_id` FOREIGN KEY (`leave_type_id`) REFERENCES `ohrm_leave_type` (`id`);
ALTER TABLE `ohrm_leave_request` ADD CONSTRAINT `fk_ohrm_leave_request_emp_number` FOREIGN KEY (`emp_number`) REFERENCES `hs_hr_employee` (`emp_number`);
ALTER TABLE `ohrm_leave_request_comment` ADD CONSTRAINT `fk_ohrm_leave_request_comment_leave_request_id` FOREIGN KEY (`leave_request_id`) REFERENCES `ohrm_leave_request` (`id`);
ALTER TABLE `ohrm_leave_request_comment` ADD CONSTRAINT `fk_ohrm_leave_request_comment_created_by_id` FOREIGN KEY (`created_by_id`) REFERENCES `ohrm_user` (`id`);
ALTER TABLE `ohrm_leave_request_comment` ADD CONSTRAINT `fk_ohrm_leave_request_comment_created_by_emp_number` FOREIGN KEY (`created_by_emp_number`) REFERENCES `hs_hr_employee` (`emp_number`);
ALTER TABLE `ohrm_leave_type` ADD CONSTRAINT `fk_ohrm_leave_type_operational_country_id` FOREIGN KEY (`operational_country_id`) REFERENCES `ohrm_operational_country` (`id`);
ALTER TABLE `ohrm_work_week` ADD CONSTRAINT `fk_ohrm_work_week_operational_country_id` FOREIGN KEY (`operational_country_id`) REFERENCES `ohrm_operational_country` (`id`);
ALTER TABLE `ohrm_auth_provider_extra_details` ADD CONSTRAINT `fk_ohrm_auth_provider_extra_details_provider_id` FOREIGN KEY (`provider_id`) REFERENCES `ohrm_openid_provider` (`id`);
ALTER TABLE `ohrm_openid_user_identity` ADD CONSTRAINT `fk_ohrm_openid_user_identity_user_id` FOREIGN KEY (`user_id`) REFERENCES `ohrm_user` (`id`);
ALTER TABLE `ohrm_openid_user_identity` ADD CONSTRAINT `fk_ohrm_openid_user_identity_provider_id` FOREIGN KEY (`provider_id`) REFERENCES `ohrm_openid_provider` (`id`);
ALTER TABLE `ohrm_kpi` ADD CONSTRAINT `fk_ohrm_kpi_job_title_code` FOREIGN KEY (`job_title_code`) REFERENCES `ohrm_job_title` (`id`);
ALTER TABLE `ohrm_performance_review` ADD CONSTRAINT `fk_ohrm_performance_review_job_title_code` FOREIGN KEY (`job_title_code`) REFERENCES `ohrm_job_title` (`id`);
ALTER TABLE `ohrm_performance_review` ADD CONSTRAINT `fk_ohrm_performance_review_department_id` FOREIGN KEY (`department_id`) REFERENCES `ohrm_subunit` (`id`);
ALTER TABLE `ohrm_performance_review` ADD CONSTRAINT `fk_ohrm_performance_review_employee_number` FOREIGN KEY (`employee_number`) REFERENCES `hs_hr_employee` (`emp_number`);
ALTER TABLE `ohrm_performance_track` ADD CONSTRAINT `fk_ohrm_performance_track_emp_number` FOREIGN KEY (`emp_number`) REFERENCES `hs_hr_employee` (`emp_number`);
ALTER TABLE `ohrm_performance_track` ADD CONSTRAINT `fk_ohrm_performance_track_added_by` FOREIGN KEY (`added_by`) REFERENCES `hs_hr_employee` (`emp_number`);
ALTER TABLE `ohrm_performance_tracker_log` ADD CONSTRAINT `fk_ohrm_performance_tracker_log_performance_track_id` FOREIGN KEY (`performance_track_id`) REFERENCES `ohrm_performance_track` (`id`);
ALTER TABLE `ohrm_performance_tracker_log` ADD CONSTRAINT `fk_ohrm_performance_tracker_log_reviewer_id` FOREIGN KEY (`reviewer_id`) REFERENCES `hs_hr_employee` (`emp_number`);
ALTER TABLE `ohrm_performance_tracker_log` ADD CONSTRAINT `fk_ohrm_performance_tracker_log_user_id` FOREIGN KEY (`user_id`) REFERENCES `ohrm_user` (`id`);
ALTER TABLE `ohrm_performance_tracker_reviewer` ADD CONSTRAINT `fk_ohrm_performance_tracker_reviewer_performance_track_id` FOREIGN KEY (`performance_track_id`) REFERENCES `ohrm_performance_track` (`id`);
ALTER TABLE `ohrm_performance_tracker_reviewer` ADD CONSTRAINT `fk_ohrm_performance_tracker_reviewer_reviewer_id` FOREIGN KEY (`reviewer_id`) REFERENCES `hs_hr_employee` (`emp_number`);
ALTER TABLE `ohrm_reviewer` ADD CONSTRAINT `fk_ohrm_reviewer_reviewer_group_id` FOREIGN KEY (`reviewer_group_id`) REFERENCES `ohrm_reviewer_group` (`id`);
ALTER TABLE `ohrm_reviewer` ADD CONSTRAINT `fk_ohrm_reviewer_review_id` FOREIGN KEY (`review_id`) REFERENCES `ohrm_performance_review` (`id`);
ALTER TABLE `ohrm_reviewer` ADD CONSTRAINT `fk_ohrm_reviewer_employee_number` FOREIGN KEY (`employee_number`) REFERENCES `hs_hr_employee` (`emp_number`);
ALTER TABLE `ohrm_reviewer_rating` ADD CONSTRAINT `fk_ohrm_reviewer_rating_review_id` FOREIGN KEY (`review_id`) REFERENCES `ohrm_performance_review` (`id`);
ALTER TABLE `ohrm_reviewer_rating` ADD CONSTRAINT `fk_ohrm_reviewer_rating_reviewer_id` FOREIGN KEY (`reviewer_id`) REFERENCES `ohrm_reviewer` (`id`);
ALTER TABLE `ohrm_reviewer_rating` ADD CONSTRAINT `fk_ohrm_reviewer_rating_kpi_id` FOREIGN KEY (`kpi_id`) REFERENCES `ohrm_kpi` (`id`);
ALTER TABLE `hs_hr_emp_attachment` ADD CONSTRAINT `fk_hs_hr_emp_attachment_emp_number` FOREIGN KEY (`emp_number`) REFERENCES `hs_hr_employee` (`emp_number`);
ALTER TABLE `hs_hr_emp_basicsalary` ADD CONSTRAINT `fk_hs_hr_emp_basicsalary_emp_number` FOREIGN KEY (`emp_number`) REFERENCES `hs_hr_employee` (`emp_number`);
ALTER TABLE `hs_hr_emp_basicsalary` ADD CONSTRAINT `fk_hs_hr_emp_basicsalary_sal_grd_code` FOREIGN KEY (`sal_grd_code`) REFERENCES `ohrm_pay_grade` (`id`);
ALTER TABLE `hs_hr_emp_basicsalary` ADD CONSTRAINT `fk_hs_hr_emp_basicsalary_currency_id` FOREIGN KEY (`currency_id`) REFERENCES `hs_hr_currency_type` (`currency_id`);
ALTER TABLE `hs_hr_emp_basicsalary` ADD CONSTRAINT `fk_hs_hr_emp_basicsalary_payperiod_code` FOREIGN KEY (`payperiod_code`) REFERENCES `hs_hr_payperiod` (`payperiod_code`);
ALTER TABLE `hs_hr_emp_contract_extend` ADD CONSTRAINT `fk_hs_hr_emp_contract_extend_emp_number` FOREIGN KEY (`emp_number`) REFERENCES `hs_hr_employee` (`emp_number`);
ALTER TABLE `hs_hr_emp_dependents` ADD CONSTRAINT `fk_hs_hr_emp_dependents_emp_number` FOREIGN KEY (`emp_number`) REFERENCES `hs_hr_employee` (`emp_number`);
ALTER TABLE `hs_hr_emp_directdebit` ADD CONSTRAINT `fk_hs_hr_emp_directdebit_salary_id` FOREIGN KEY (`salary_id`) REFERENCES `hs_hr_emp_basicsalary` (`id`) ON DELETE CASCADE;
ALTER TABLE `hs_hr_emp_emergency_contacts` ADD CONSTRAINT `fk_hs_hr_emp_emergency_contacts_emp_number` FOREIGN KEY (`emp_number`) REFERENCES `hs_hr_employee` (`emp_number`);
ALTER TABLE `hs_hr_emp_language` ADD CONSTRAINT `fk_hs_hr_emp_language_emp_number` FOREIGN KEY (`emp_number`) REFERENCES `hs_hr_employee` (`emp_number`);
ALTER TABLE `hs_hr_emp_language` ADD CONSTRAINT `fk_hs_hr_emp_language_lang_id` FOREIGN KEY (`lang_id`) REFERENCES `ohrm_language` (`id`);
ALTER TABLE `hs_hr_emp_locations` ADD CONSTRAINT `fk_hs_hr_emp_locations_emp_number` FOREIGN KEY (`emp_number`) REFERENCES `hs_hr_employee` (`emp_number`);
ALTER TABLE `hs_hr_emp_locations` ADD CONSTRAINT `fk_hs_hr_emp_locations_location_id` FOREIGN KEY (`location_id`) REFERENCES `ohrm_location` (`id`);
ALTER TABLE `hs_hr_emp_member_detail` ADD CONSTRAINT `fk_hs_hr_emp_member_detail_emp_number` FOREIGN KEY (`emp_number`) REFERENCES `hs_hr_employee` (`emp_number`);
ALTER TABLE `hs_hr_emp_member_detail` ADD CONSTRAINT `fk_hs_hr_emp_member_detail_membship_code` FOREIGN KEY (`membship_code`) REFERENCES `ohrm_membership` (`id`);
ALTER TABLE `hs_hr_emp_passport` ADD CONSTRAINT `fk_hs_hr_emp_passport_emp_number` FOREIGN KEY (`emp_number`) REFERENCES `hs_hr_employee` (`emp_number`);
ALTER TABLE `hs_hr_emp_picture` ADD CONSTRAINT `fk_hs_hr_emp_picture_emp_number` FOREIGN KEY (`emp_number`) REFERENCES `hs_hr_employee` (`emp_number`);
ALTER TABLE `hs_hr_emp_reportto` ADD CONSTRAINT `fk_hs_hr_emp_reportto_erep_sup_emp_number` FOREIGN KEY (`erep_sup_emp_number`) REFERENCES `hs_hr_employee` (`emp_number`);
ALTER TABLE `hs_hr_emp_reportto` ADD CONSTRAINT `fk_hs_hr_emp_reportto_erep_sub_emp_number` FOREIGN KEY (`erep_sub_emp_number`) REFERENCES `hs_hr_employee` (`emp_number`);
ALTER TABLE `hs_hr_emp_reportto` ADD CONSTRAINT `fk_hs_hr_emp_reportto_erep_reporting_mode` FOREIGN KEY (`erep_reporting_mode`) REFERENCES `ohrm_emp_reporting_method` (`reporting_method_id`);
ALTER TABLE `hs_hr_emp_skill` ADD CONSTRAINT `fk_hs_hr_emp_skill_emp_number` FOREIGN KEY (`emp_number`) REFERENCES `hs_hr_employee` (`emp_number`);
ALTER TABLE `hs_hr_emp_skill` ADD CONSTRAINT `fk_hs_hr_emp_skill_skill_id` FOREIGN KEY (`skill_id`) REFERENCES `ohrm_skill` (`id`);
ALTER TABLE `hs_hr_emp_us_tax` ADD CONSTRAINT `fk_hs_hr_emp_us_tax_emp_number` FOREIGN KEY (`emp_number`) REFERENCES `hs_hr_employee` (`emp_number`);
ALTER TABLE `hs_hr_emp_work_experience` ADD CONSTRAINT `fk_hs_hr_emp_work_experience_emp_number` FOREIGN KEY (`emp_number`) REFERENCES `hs_hr_employee` (`emp_number`);
ALTER TABLE `hs_hr_employee` ADD CONSTRAINT `fk_hs_hr_employee_nation_code` FOREIGN KEY (`nation_code`) REFERENCES `ohrm_nationality` (`id`);
ALTER TABLE `hs_hr_employee` ADD CONSTRAINT `fk_hs_hr_employee_emp_status` FOREIGN KEY (`emp_status`) REFERENCES `ohrm_employment_status` (`id`);
ALTER TABLE `hs_hr_employee` ADD CONSTRAINT `fk_hs_hr_employee_job_title_code` FOREIGN KEY (`job_title_code`) REFERENCES `ohrm_job_title` (`id`);
ALTER TABLE `hs_hr_employee` ADD CONSTRAINT `fk_hs_hr_employee_eeo_cat_code` FOREIGN KEY (`eeo_cat_code`) REFERENCES `ohrm_job_category` (`id`);
ALTER TABLE `hs_hr_employee` ADD CONSTRAINT `fk_hs_hr_employee_work_station` FOREIGN KEY (`work_station`) REFERENCES `ohrm_subunit` (`id`);
ALTER TABLE `hs_hr_employee` ADD CONSTRAINT `fk_hs_hr_employee_termination_id` FOREIGN KEY (`termination_id`) REFERENCES `ohrm_emp_termination` (`id`);
ALTER TABLE `ohrm_emp_education` ADD CONSTRAINT `fk_ohrm_emp_education_emp_number` FOREIGN KEY (`emp_number`) REFERENCES `hs_hr_employee` (`emp_number`);
ALTER TABLE `ohrm_emp_education` ADD CONSTRAINT `fk_ohrm_emp_education_education_id` FOREIGN KEY (`education_id`) REFERENCES `ohrm_education` (`id`);
ALTER TABLE `ohrm_emp_license` ADD CONSTRAINT `fk_ohrm_emp_license_license_id` FOREIGN KEY (`license_id`) REFERENCES `ohrm_license` (`id`);
ALTER TABLE `ohrm_emp_license` ADD CONSTRAINT `fk_ohrm_emp_license_emp_number` FOREIGN KEY (`emp_number`) REFERENCES `hs_hr_employee` (`emp_number`);
ALTER TABLE `ohrm_emp_termination` ADD CONSTRAINT `fk_ohrm_emp_termination_reason_id` FOREIGN KEY (`reason_id`) REFERENCES `ohrm_emp_termination_reason` (`id`);
ALTER TABLE `ohrm_emp_termination` ADD CONSTRAINT `fk_ohrm_emp_termination_emp_number` FOREIGN KEY (`emp_number`) REFERENCES `hs_hr_employee` (`emp_number`);
ALTER TABLE `ohrm_employee_work_shift` ADD CONSTRAINT `fk_ohrm_employee_work_shift_work_shift_id` FOREIGN KEY (`work_shift_id`) REFERENCES `ohrm_work_shift` (`id`);
ALTER TABLE `ohrm_employee_work_shift` ADD CONSTRAINT `fk_ohrm_employee_work_shift_emp_number` FOREIGN KEY (`emp_number`) REFERENCES `hs_hr_employee` (`emp_number`);
ALTER TABLE `ohrm_job_candidate` ADD CONSTRAINT `fk_ohrm_job_candidate_added_person` FOREIGN KEY (`added_person`) REFERENCES `hs_hr_employee` (`emp_number`);
ALTER TABLE `ohrm_job_candidate_attachment` ADD CONSTRAINT `fk_ohrm_job_candidate_attachment_candidate_id` FOREIGN KEY (`candidate_id`) REFERENCES `ohrm_job_candidate` (`id`);
ALTER TABLE `ohrm_job_candidate_history` ADD CONSTRAINT `fk_ohrm_job_candidate_history_candidate_id` FOREIGN KEY (`candidate_id`) REFERENCES `ohrm_job_candidate` (`id`);
ALTER TABLE `ohrm_job_candidate_history` ADD CONSTRAINT `fk_ohrm_job_candidate_history_vacancy_id` FOREIGN KEY (`vacancy_id`) REFERENCES `ohrm_job_vacancy` (`id`);
ALTER TABLE `ohrm_job_candidate_history` ADD CONSTRAINT `fk_ohrm_job_candidate_history_interview_id` FOREIGN KEY (`interview_id`) REFERENCES `ohrm_job_interview` (`id`);
ALTER TABLE `ohrm_job_candidate_history` ADD CONSTRAINT `fk_ohrm_job_candidate_history_performed_by` FOREIGN KEY (`performed_by`) REFERENCES `hs_hr_employee` (`emp_number`);
ALTER TABLE `ohrm_job_candidate_vacancy` ADD CONSTRAINT `fk_ohrm_job_candidate_vacancy_candidate_id` FOREIGN KEY (`candidate_id`) REFERENCES `ohrm_job_candidate` (`id`);
ALTER TABLE `ohrm_job_candidate_vacancy` ADD CONSTRAINT `fk_ohrm_job_candidate_vacancy_vacancy_id` FOREIGN KEY (`vacancy_id`) REFERENCES `ohrm_job_vacancy` (`id`);
ALTER TABLE `ohrm_job_interview` ADD CONSTRAINT `fk_ohrm_job_interview_candidate_vacancy_id` FOREIGN KEY (`candidate_vacancy_id`) REFERENCES `ohrm_job_candidate_vacancy` (`id`);
ALTER TABLE `ohrm_job_interview` ADD CONSTRAINT `fk_ohrm_job_interview_candidate_id` FOREIGN KEY (`candidate_id`) REFERENCES `ohrm_job_candidate` (`id`);
ALTER TABLE `ohrm_job_interview_attachment` ADD CONSTRAINT `fk_ohrm_job_interview_attachment_interview_id` FOREIGN KEY (`interview_id`) REFERENCES `ohrm_job_interview` (`id`);
ALTER TABLE `ohrm_job_interview_interviewer` ADD CONSTRAINT `fk_ohrm_job_interview_interviewer_interview_id` FOREIGN KEY (`interview_id`) REFERENCES `ohrm_job_interview` (`id`);
ALTER TABLE `ohrm_job_interview_interviewer` ADD CONSTRAINT `fk_ohrm_job_interview_interviewer_interviewer_id` FOREIGN KEY (`interviewer_id`) REFERENCES `hs_hr_employee` (`emp_number`);
ALTER TABLE `ohrm_job_vacancy` ADD CONSTRAINT `fk_ohrm_job_vacancy_job_title_code` FOREIGN KEY (`job_title_code`) REFERENCES `ohrm_job_title` (`id`);
ALTER TABLE `ohrm_job_vacancy` ADD CONSTRAINT `fk_ohrm_job_vacancy_hiring_manager_id` FOREIGN KEY (`hiring_manager_id`) REFERENCES `hs_hr_employee` (`emp_number`);
ALTER TABLE `ohrm_job_vacancy_attachment` ADD CONSTRAINT `fk_ohrm_job_vacancy_attachment_vacancy_id` FOREIGN KEY (`vacancy_id`) REFERENCES `ohrm_job_vacancy` (`id`);
ALTER TABLE `ohrm_project` ADD CONSTRAINT `fk_ohrm_project_customer_id` FOREIGN KEY (`customer_id`) REFERENCES `ohrm_customer` (`customer_id`);
ALTER TABLE `ohrm_project_activity` ADD CONSTRAINT `fk_ohrm_project_activity_project_id` FOREIGN KEY (`project_id`) REFERENCES `ohrm_project` (`project_id`);
ALTER TABLE `ohrm_project_admin` ADD CONSTRAINT `fk_ohrm_project_admin_project_id` FOREIGN KEY (`project_id`) REFERENCES `ohrm_project` (`project_id`);
ALTER TABLE `ohrm_project_admin` ADD CONSTRAINT `fk_ohrm_project_admin_emp_number` FOREIGN KEY (`emp_number`) REFERENCES `hs_hr_employee` (`emp_number`);
ALTER TABLE `ohrm_timesheet` ADD CONSTRAINT `fk_ohrm_timesheet_employee_id` FOREIGN KEY (`employee_id`) REFERENCES `hs_hr_employee` (`emp_number`);
ALTER TABLE `ohrm_timesheet_action_log` ADD CONSTRAINT `fk_ohrm_timesheet_action_log_performed_by` FOREIGN KEY (`performed_by`) REFERENCES `ohrm_user` (`id`);
ALTER TABLE `ohrm_timesheet_action_log` ADD CONSTRAINT `fk_ohrm_timesheet_action_log_timesheet_id` FOREIGN KEY (`timesheet_id`) REFERENCES `ohrm_timesheet` (`timesheet_id`);
ALTER TABLE `ohrm_timesheet_item` ADD CONSTRAINT `fk_ohrm_timesheet_item_timesheet_id` FOREIGN KEY (`timesheet_id`) REFERENCES `ohrm_timesheet` (`timesheet_id`);
ALTER TABLE `ohrm_timesheet_item` ADD CONSTRAINT `fk_ohrm_timesheet_item_project_id` FOREIGN KEY (`project_id`) REFERENCES `ohrm_project` (`project_id`);
ALTER TABLE `ohrm_timesheet_item` ADD CONSTRAINT `fk_ohrm_timesheet_item_activity_id` FOREIGN KEY (`activity_id`) REFERENCES `ohrm_project_activity` (`activity_id`);
ALTER TABLE `ohrm_timesheet_item` ADD CONSTRAINT `fk_ohrm_timesheet_item_employee_id` FOREIGN KEY (`employee_id`) REFERENCES `hs_hr_employee` (`emp_number`);
ALTER TABLE `ohrm_workspace_notification_log` ADD CONSTRAINT `fk_ohrm_workspace_notification_log_registration_id` FOREIGN KEY (`registration_id`) REFERENCES `ohrm_workspace_notification_registration` (`id`) ON DELETE CASCADE;
ALTER TABLE `ohrm_workspace_notification_registration_subunit` ADD CONSTRAINT `fk_ohrm_workspace_notification_registration_subunit_registration` FOREIGN KEY (`registration_id`) REFERENCES `ohrm_workspace_notification_registration` (`id`) ON DELETE CASCADE;
ALTER TABLE `ohrm_workspace_notification_registration_subunit` ADD CONSTRAINT `fk_ohrm_workspace_notification_registration_subunit_subunit_id` FOREIGN KEY (`subunit_id`) REFERENCES `ohrm_subunit` (`id`) ON DELETE CASCADE;

SET FOREIGN_KEY_CHECKS=1;
