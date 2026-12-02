-- migrate:up

CREATE TABLE `seed` (
  `idx` varchar(255) NOT NULL COMMENT 'Index identifier',
  `val` bigint(20) NOT NULL DEFAULT 0 COMMENT 'Seed value',
  PRIMARY KEY (`idx`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci COMMENT='Index seeds';

CREATE TABLE `version` (
	`id` INT(11) NOT NULL AUTO_INCREMENT COMMENT 'Identifier',
	`index_name` VARCHAR(50) NOT NULL COMMENT 'Index name' COLLATE 'utf8mb4_general_ci',
	`val` CHAR(32) NOT NULL COMMENT 'Version value' COLLATE 'utf8mb4_general_ci',
	`reg_dt` DATETIME NOT NULL COMMENT 'Registration date-time',
	PRIMARY KEY (`id`) USING BTREE
)
COMMENT='Index versions'
COLLATE='utf8mb4_general_ci'
ENGINE=InnoDB
;

-- migrate:down

DROP TABLE `seed`, `version`;