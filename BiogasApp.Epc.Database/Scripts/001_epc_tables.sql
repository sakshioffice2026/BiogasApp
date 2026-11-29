-- EPC tables (MySQL 8). Run once against the BiogasApp database.

CREATE TABLE IF NOT EXISTS `epc_enquiries` (
    `id` BIGINT NOT NULL AUTO_INCREMENT,
    `enquiry_no` VARCHAR(30) NOT NULL,
    `client_name` VARCHAR(200) NOT NULL,
    `contact_person` VARCHAR(150) NULL,
    `enquiry_date` DATE NOT NULL,
    `email` VARCHAR(150) NULL,
    `phone` VARCHAR(30) NULL,
    `project_name` VARCHAR(200) NOT NULL,
    `plant_type` TINYINT UNSIGNED NOT NULL,
    `industry_type` TINYINT UNSIGNED NOT NULL,
    `zld_required` TINYINT(1) NOT NULL DEFAULT 0,
    `site_location` VARCHAR(250) NULL,
    `status` TINYINT UNSIGNED NOT NULL,
    `remarks` VARCHAR(1000) NULL,
    `is_deleted` TINYINT(1) NOT NULL DEFAULT 0,
    `created_at` DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    `updated_at` DATETIME(6) NULL,
    PRIMARY KEY (`id`),
    UNIQUE KEY `ux_epc_enquiries_no` (`enquiry_no`),
    KEY `ix_epc_enquiries_status` (`status`),
    KEY `ix_epc_enquiries_plant_type` (`plant_type`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `epc_enquiry_streams` (
    `id` BIGINT NOT NULL AUTO_INCREMENT,
    `enquiry_id` BIGINT NOT NULL,
    `stream_name` VARCHAR(150) NOT NULL,
    `flow_m3_per_day` DECIMAL(12,2) NOT NULL,
    `cod_mg_l` DECIMAL(12,2) NOT NULL,
    `bod_mg_l` DECIMAL(12,2) NOT NULL,
    `tss_mg_l` DECIMAL(12,2) NOT NULL,
    `tds_mg_l` DECIMAL(12,2) NOT NULL,
    `oil_grease_mg_l` DECIMAL(12,2) NOT NULL,
    `ph` DECIMAL(4,2) NOT NULL,
    `temperature_c` DECIMAL(5,2) NOT NULL,
    `is_deleted` TINYINT(1) NOT NULL DEFAULT 0,
    `created_at` DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    `updated_at` DATETIME(6) NULL,
    PRIMARY KEY (`id`),
    CONSTRAINT `fk_epc_enquiry_streams_enquiry` FOREIGN KEY (`enquiry_id`) REFERENCES `epc_enquiries` (`id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `epc_projects` (
    `id` BIGINT NOT NULL AUTO_INCREMENT,
    `project_code` VARCHAR(30) NOT NULL,
    `name` VARCHAR(200) NOT NULL,
    `client_name` VARCHAR(200) NOT NULL,
    `plant_type` TINYINT UNSIGNED NOT NULL,
    `industry_type` TINYINT UNSIGNED NOT NULL,
    `zld_required` TINYINT(1) NOT NULL DEFAULT 0,
    `site_location` VARCHAR(250) NULL,
    `remarks` VARCHAR(1000) NULL,
    `enquiry_id` BIGINT NULL,
    `source_proposal_id` BIGINT NULL,
    `is_deleted` TINYINT(1) NOT NULL DEFAULT 0,
    `created_at` DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    `updated_at` DATETIME(6) NULL,
    PRIMARY KEY (`id`),
    UNIQUE KEY `ux_epc_projects_code` (`project_code`),
    CONSTRAINT `fk_epc_projects_enquiry` FOREIGN KEY (`enquiry_id`) REFERENCES `epc_enquiries` (`id`) ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `epc_wastewater_streams` (
    `id` BIGINT NOT NULL AUTO_INCREMENT,
    `enquiry_id` BIGINT NULL,
    `project_id` BIGINT NULL,
    `stream_name` VARCHAR(150) NOT NULL,
    `flow_m3_per_day` DECIMAL(12,2) NOT NULL,
    `cod_mg_l` DECIMAL(12,2) NOT NULL,
    `bod_mg_l` DECIMAL(12,2) NOT NULL,
    `tss_mg_l` DECIMAL(12,2) NOT NULL,
    `tds_mg_l` DECIMAL(12,2) NOT NULL,
    `oil_grease_mg_l` DECIMAL(12,2) NOT NULL,
    `ph` DECIMAL(4,2) NOT NULL,
    `temperature_c` DECIMAL(5,2) NOT NULL,
    `is_deleted` TINYINT(1) NOT NULL DEFAULT 0,
    `created_at` DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    `updated_at` DATETIME(6) NULL,
    PRIMARY KEY (`id`),
    CONSTRAINT `fk_epc_wastewater_streams_enquiry` FOREIGN KEY (`enquiry_id`) REFERENCES `epc_enquiries` (`id`),
    CONSTRAINT `fk_epc_wastewater_streams_project` FOREIGN KEY (`project_id`) REFERENCES `epc_projects` (`id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `epc_proposals` (
    `id` BIGINT NOT NULL AUTO_INCREMENT,
    `project_id` BIGINT NULL,
    `enquiry_id` BIGINT NULL,
    `proposal_no` VARCHAR(40) NOT NULL,
    `version_no` INT NOT NULL,
    `status` TINYINT UNSIGNED NOT NULL,
    `currency_code` CHAR(3) NOT NULL,
    `total_cost` DECIMAL(16,2) NOT NULL,
    `notes` TEXT NULL,
    `created_at` DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    `updated_at` DATETIME(6) NULL,
    PRIMARY KEY (`id`),
    UNIQUE KEY `ux_epc_proposals_no_version` (`proposal_no`, `version_no`),
    CONSTRAINT `fk_epc_proposals_project` FOREIGN KEY (`project_id`) REFERENCES `epc_projects` (`id`) ON DELETE CASCADE,
    CONSTRAINT `fk_epc_proposals_enquiry` FOREIGN KEY (`enquiry_id`) REFERENCES `epc_enquiries` (`id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `epc_proposal_line_items` (
    `id` BIGINT NOT NULL AUTO_INCREMENT,
    `proposal_id` BIGINT NOT NULL,
    `category` TINYINT UNSIGNED NOT NULL,
    `sort_order` INT NOT NULL,
    `description` VARCHAR(300) NOT NULL,
    `unit` VARCHAR(20) NOT NULL,
    `quantity` DECIMAL(14,3) NOT NULL,
    `rate` DECIMAL(14,2) NOT NULL,
    `amount` DECIMAL(18,2) GENERATED ALWAYS AS (ROUND(`quantity` * `rate`, 2)) STORED,
    `created_at` DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    `updated_at` DATETIME(6) NULL,
    PRIMARY KEY (`id`),
    KEY `ix_epc_proposal_line_items_category` (`category`),
    CONSTRAINT `fk_epc_proposal_line_items_proposal` FOREIGN KEY (`proposal_id`) REFERENCES `epc_proposals` (`id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `epc_proposal_status_history` (
    `id` BIGINT NOT NULL AUTO_INCREMENT,
    `proposal_id` BIGINT NOT NULL,
    `from_status` TINYINT UNSIGNED NULL,
    `to_status` TINYINT UNSIGNED NOT NULL,
    `changed_by` VARCHAR(100) NULL,
    `remarks` VARCHAR(500) NULL,
    `created_at` DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    `updated_at` DATETIME(6) NULL,
    PRIMARY KEY (`id`),
    CONSTRAINT `fk_epc_status_history_proposal` FOREIGN KEY (`proposal_id`) REFERENCES `epc_proposals` (`id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `epc_treatment_trains` (
    `id` BIGINT NOT NULL AUTO_INCREMENT,
    `proposal_id` BIGINT NOT NULL,
    `train_name` VARCHAR(150) NOT NULL,
    `is_user_override` TINYINT(1) NOT NULL DEFAULT 0,
    `created_at` DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    `updated_at` DATETIME(6) NULL,
    PRIMARY KEY (`id`),
    CONSTRAINT `fk_epc_treatment_trains_proposal` FOREIGN KEY (`proposal_id`) REFERENCES `epc_proposals` (`id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `epc_unit_operations` (
    `id` BIGINT NOT NULL AUTO_INCREMENT,
    `train_id` BIGINT NOT NULL,
    `sequence_no` INT NOT NULL,
    `unit_type` TINYINT UNSIGNED NOT NULL,
    `created_at` DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    `updated_at` DATETIME(6) NULL,
    PRIMARY KEY (`id`),
    UNIQUE KEY `ux_epc_unit_operations_sequence` (`train_id`, `sequence_no`),
    CONSTRAINT `fk_epc_unit_operations_train` FOREIGN KEY (`train_id`) REFERENCES `epc_treatment_trains` (`id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `epc_equipment_items` (
    `id` BIGINT NOT NULL AUTO_INCREMENT,
    `unit_operation_id` BIGINT NOT NULL,
    `tag_no` VARCHAR(30) NOT NULL,
    `description` VARCHAR(300) NOT NULL,
    `material` TINYINT UNSIGNED NOT NULL,
    `parameters_json` JSON NULL,
    `created_at` DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    `updated_at` DATETIME(6) NULL,
    PRIMARY KEY (`id`),
    CONSTRAINT `fk_epc_equipment_items_unit` FOREIGN KEY (`unit_operation_id`) REFERENCES `epc_unit_operations` (`id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `epc_boq_lines` (
    `id` BIGINT NOT NULL AUTO_INCREMENT,
    `proposal_id` BIGINT NOT NULL,
    `equipment_item_id` BIGINT NULL,
    `category` TINYINT UNSIGNED NOT NULL,
    `tag_no` VARCHAR(30) NULL,
    `item_description` VARCHAR(300) NOT NULL,
    `unit` VARCHAR(20) NOT NULL,
    `quantity` DECIMAL(14,3) NOT NULL,
    `rate` DECIMAL(14,2) NOT NULL,
    `amount` DECIMAL(18,2) GENERATED ALWAYS AS (ROUND(`quantity` * `rate`, 2)) STORED,
    `created_at` DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    `updated_at` DATETIME(6) NULL,
    PRIMARY KEY (`id`),
    KEY `ix_epc_boq_lines_category` (`category`),
    CONSTRAINT `fk_epc_boq_lines_proposal` FOREIGN KEY (`proposal_id`) REFERENCES `epc_proposals` (`id`) ON DELETE CASCADE,
    CONSTRAINT `fk_epc_boq_lines_equipment` FOREIGN KEY (`equipment_item_id`) REFERENCES `epc_equipment_items` (`id`) ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `epc_drawing_records` (
    `id` BIGINT NOT NULL AUTO_INCREMENT,
    `proposal_id` BIGINT NOT NULL,
    `drawing_type` TINYINT UNSIGNED NOT NULL,
    `drawing_no` VARCHAR(50) NULL,
    `file_name` VARCHAR(250) NOT NULL,
    `file_path` VARCHAR(500) NOT NULL,
    `created_at` DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    `updated_at` DATETIME(6) NULL,
    PRIMARY KEY (`id`),
    CONSTRAINT `fk_epc_drawing_records_proposal` FOREIGN KEY (`proposal_id`) REFERENCES `epc_proposals` (`id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `epc_design_rules` (
    `id` BIGINT NOT NULL AUTO_INCREMENT,
    `plant_type` TINYINT UNSIGNED NOT NULL,
    `category` VARCHAR(30) NOT NULL,
    `rule_code` VARCHAR(80) NOT NULL,
    `parameter` VARCHAR(80) NOT NULL,
    `applies_to` VARCHAR(100) NULL,
    `min_value` DECIMAL(16,4) NULL,
    `max_value` DECIMAL(16,4) NULL,
    `unit` VARCHAR(30) NULL,
    `authority` VARCHAR(60) NOT NULL,
    `source_reference` VARCHAR(300) NULL,
    `is_verified` TINYINT(1) NOT NULL DEFAULT 0,
    `is_active` TINYINT(1) NOT NULL DEFAULT 1,
    `remarks` VARCHAR(500) NULL,
    `created_at` DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    `updated_at` DATETIME(6) NULL,
    PRIMARY KEY (`id`),
    UNIQUE KEY `ux_epc_design_rules_code` (`rule_code`),
    KEY `ix_epc_design_rules_plant_category` (`plant_type`, `category`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `epc_rate_cards` (
    `id` BIGINT NOT NULL AUTO_INCREMENT,
    `item_code` VARCHAR(40) NOT NULL,
    `description` VARCHAR(250) NOT NULL,
    `unit` VARCHAR(20) NOT NULL,
    `rate` DECIMAL(14,2) NOT NULL,
    `currency_code` CHAR(3) NOT NULL,
    `effective_from` DATE NOT NULL,
    `is_active` TINYINT(1) NOT NULL DEFAULT 1,
    `created_at` DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    `updated_at` DATETIME(6) NULL,
    PRIMARY KEY (`id`),
    UNIQUE KEY `ux_epc_rate_cards_item_date` (`item_code`, `effective_from`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

ALTER TABLE `epc_projects`
    ADD CONSTRAINT `fk_epc_projects_source_proposal` FOREIGN KEY (`source_proposal_id`) REFERENCES `epc_proposals` (`id`) ON DELETE SET NULL;
