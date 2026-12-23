CREATE ROLE inventory_migrator LOGIN;

CREATE ROLE inventory_web LOGIN;

CREATE ROLE inventory_collector LOGIN;

CREATE DATABASE inventory
    OWNER inventory_migrator
    ENCODING 'UTF8';

REVOKE ALL ON DATABASE inventory FROM PUBLIC;

GRANT CONNECT ON DATABASE inventory
    TO inventory_web, inventory_collector;